using System;
using System.Xml;
using System.Data;
using System.Net.Mail;

using System.IO;
using System.Collections;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
//using CCH_AFIS_INTERFACE.aoc_web_service;
using CCH_AFIS.aoc_web_service;
using System.Threading;
using System.Text.RegularExpressions;
using System.Text;
using System.Configuration;
using System.Xml.Linq;
using System.Linq;
using CCH_AFIS.CommunicationPackages;
using CCH_AFIS.Managers;
using System.Collections.Generic;





namespace CCH_AFIS
{
    /// <summary>
    /// 
    ///name:Utilities
    ///developer:John W Tomme 
    ///Date:Dec 1, 2005
    ///Update September 30 2017
    ///Description: Base Static Class of functions used throughout this service
    ///
    ///
    ///
    ///
    /// </summary>
    public class Utilities
    {

        #region dead code
        //public static void sendADDS(DataSet ds, string server, string templateLocation, string mailto, string temp_location
        //    , string mailfrom, bool sendtoFBI)
        //{
        //    try
        //    {
        //        string TCN = Convert.ToString(ds.Tables["header"].Rows[0]["tcn"]);
        //        string strDATE = AfisDateTimefromString(DateTime.Now);

        //        string messageID = System.Guid.NewGuid().ToString();
        //        string FBI = "";
        //        if (sendtoFBI)
        //            FBI = "Y";
        //        else
        //            FBI = "N";

        //        sendADDSResponse(TCN, strDATE, templateLocation, temp_location, messageID, FBI,dnaRequired, mailto, mailfrom, server);


        //    }
        //    catch (Exception ex)
        //    {
        //        LogError("Success mail to AFIS Failure" + ex.Message);

        //    }







        //}

        #endregion


        #region Response Methods

        #endregion

        #region Communication Methods

        public static void SendAfisData(IAFISComm message)
        {
            
        
        }

        public static bool ProcessOutboundAfisMessage(XDocument outFile, string MessageType, string TCN, string mailto, string mailfrom, string smtpServer)
        {
            bool success = false;
            if (ConfigHelper.ProcessAfisEmailMessages)
            {
                MemoryStream memorystream = new MemoryStream(UTF32Encoding.Default.GetBytes(outFile.ToString()));

                Utilities.sendEmail(memorystream, mailto, mailfrom, MessageType, TCN, smtpServer);
                success = true;
            }

            if (ConfigHelper.ProcessAfisQueueMessages)
            {
                //if email is active send email afis
                //m.
                IAFISComm descMessage = AFISQueueMessage.CreateAndSendAfisData(ConfigHelper.AfisOutboundQueuePath,
                    MessageType, TCN, outFile);
                if (descMessage.Success)
                {

                    success = true;

                }
                else
                {
                    Utilities.LogError(descMessage.ErrorMessage);
                    success = false;
                }

            }
            return success;
        }
      
        public static void sendEmail(string att_path, string mailto, string mailfrom, string messageType, string messageID, string smtpServer)
        {
            try
            {
                string subject = "Response to " + messageType + ":" + messageID;

                MailMessage mail = new MailMessage(mailfrom, mailto, subject, "ResponseAttached");


                if (File.Exists(att_path))
                {
                    string storagePath = "";



                    StreamReader sr = new StreamReader(att_path);

                    string xmlString = sr.ReadToEnd();

                    sr.Close();

                    MemoryStream memorystream = new MemoryStream(UTF32Encoding.Default.GetBytes(xmlString));

                    memorystream.Position = 0;




                    FileInfo fi = new FileInfo(att_path);
                    //Attachment data = new Attachment(att_path, System.Net.Mime.MediaTypeNames.Application.Octet);
                    Attachment data = new Attachment(memorystream, fi.Name, System.Net.Mime.MediaTypeNames.Application.Octet);
                    // Add time stamp information for the file.
                    System.Net.Mime.ContentDisposition disposition = data.ContentDisposition;
                    disposition.CreationDate = System.IO.File.GetCreationTime(att_path);
                    disposition.ModificationDate = System.IO.File.GetLastWriteTime(att_path);
                    disposition.ReadDate = System.IO.File.GetLastAccessTime(att_path);
                    // Add the file attachment to this e-mail message.
                    mail.Attachments.Add(data);
                }

                SmtpClient client = new SmtpClient(smtpServer);
                // Add credentials if the SMTP server requires them.
                //client.Credentials = CredentialCache.DefaultNetworkCredentials;
                try
                {
                    client.Send(mail);
                    LogEvent("Sid Response Returned Message Sent " + subject + " " + mailto);
                }
                catch
                {
                    //try again with localhost
                    client = new SmtpClient("localhost");
                    client.Send(mail);

                }
            }
            catch (SmtpException smx)
            {
                LogError(smx.Message);
                LogError(smx.InnerException.Message);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
            }




        }


        public static void sendEmail(MemoryStream memorystream, string mailto, string mailfrom, string messageType, string messageID, string smtpServer)
        {
            try
            {
                string subject = "Response to " + messageType + ":" + messageID;

                MailMessage mail = new MailMessage(mailfrom, mailto, subject, "ResponseAttached");
                memorystream.Position = 0;





                //Attachment data = new Attachment(att_path, System.Net.Mime.MediaTypeNames.Application.Octet);
                Attachment data = new Attachment(memorystream, Guid.NewGuid().ToString() + ".xml", System.Net.Mime.MediaTypeNames.Application.Octet);
                // Add time stamp information for the file.
                System.Net.Mime.ContentDisposition disposition = data.ContentDisposition;
                disposition.CreationDate = DateTime.Now;
                disposition.ModificationDate = DateTime.Now;
                disposition.ReadDate = DateTime.Now;
                // Add the file attachment to this e-mail message.
                mail.Attachments.Add(data);


                SmtpClient client = new SmtpClient(smtpServer);
                // Add credentials if the SMTP server requires them.
                //client.Credentials = CredentialCache.DefaultNetworkCredentials;
                try
                {
                    client.Send(mail);
                    LogEvent("Sid Response Returned Message Sent " + subject + " " + mailto);
                }
                catch
                {
                    //try again with localhost
                    client = new SmtpClient("localhost");
                    client.Send(mail);

                }
            }
            catch (SmtpException smx)
            {
                LogError(smx.Message);
                LogError(smx.InnerException.Message);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
            }




        }

        public static void QueueSFTP(XDocument Message, string messageType, string messageID, string QueuePath)
        {
            try
            {
                FileInfo fi = new FileInfo(QueuePath);
                if (fi.Name.StartsWith("-"))
                {
                    var n = DateTime.Now.Millisecond.ToString() + fi.Name;
                    var q = QueuePath.Replace(fi.Name, n);
                    File.WriteAllText(q, Message.ToString());
                }
                else
                {
                    File.WriteAllText(QueuePath, Message.ToString());
                }
            }            
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                throw ex;
            }
        }

        #endregion

        #region Logging Methods
        /*
       * name:LogEvent
       * developer:John W Tomme 
       * Date:Dec 1, 2005  
       * parameters: string evt	
       * returns:  none
       * description: logs basic events to the event viewer of the host machine. 
       * Application looks for a a File Named LogEvents. If that file 
       * exits in the application directory, it logs the information event to Application event Log, 
       * otherwise the event is ignored
       */
        public static void LogEvent(string evt)
        {
            string tempPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string path = tempPath.Substring(0, tempPath.LastIndexOf(@"\"));
            string filePath = path + @"\LogEvents.txt";
            if (File.Exists(filePath))
            {

                try
                {
                    if (!System.Diagnostics.EventLog.SourceExists("CCH_AFIS_INTERFACE"))
                        System.Diagnostics.EventLog.CreateEventSource(
                                        "CCH_AFIS_INTERFACE", "Application");
                    EventLog el = new EventLog("Application");
                    el.Source = "CCH_AFIS_INTERFACE";


                    if (evt.Length > 32766)
                    {

                        el.WriteEntry(evt.Substring(0, 32766), System.Diagnostics.EventLogEntryType.Information);

                    }
                    else
                    {
                        el.WriteEntry(evt, System.Diagnostics.EventLogEntryType.Information);

                    }




                }
                catch (Exception ex)
                {

                    ErrorLog.write("unable to log to event viewer " + ex.Message);
                    ErrorLog.write(evt);


                }
            }



        }
        /*
       * name: LogError
       * developer:John W Tomme 
       * Date:Dec 1, 2005  
       * parameters: string
       * returns:  none
       * description: Logs the evt to the Application event log as an Error.
       */
        public static void LogError(string evt)
        {
            string callingMethod = "\n";
            try
            {
                //get the calling method from Reflection
                StackTrace oStack = new StackTrace(true);

                for (int i = 1; i < oStack.FrameCount; i++)
                {

                    callingMethod += oStack.GetFrame(i).GetMethod().ReflectedType.FullName;
                    callingMethod += "." + oStack.GetFrame(i).GetMethod().Name;
                    callingMethod += "\n";
                }

            }
            catch { }

            try
            {
                if (!System.Diagnostics.EventLog.SourceExists("CCH_AFIS_INTERFACE"))
                    System.Diagnostics.EventLog.CreateEventSource(
                                    "CCH_AFIS_INTERFACE", "Application");
                EventLog el = new EventLog("Application");
                el.Source = "CCH_AFIS_INTERFACE";

                if (evt.Length > 32766)
                    el.WriteEntry("Error in " + callingMethod + "\n" + evt.Substring(0, 32766), System.Diagnostics.EventLogEntryType.Error);
                else
                    el.WriteEntry("Error in " + callingMethod + "\n" + evt, System.Diagnostics.EventLogEntryType.Error);


            }
            catch (Exception ex)
            {

                ErrorLog.write("unable to log to event viewer " + ex.Message);
                ErrorLog.write(evt);


            }



        }


        public static void LogError(Exception ex)
        {

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(ex.Message);
            sb.AppendLine(ex.StackTrace);
            if (ex.InnerException != null)
            {
                Exception iex = ex.InnerException;
                sb.AppendLine(iex.Message);
                sb.AppendLine(iex.StackTrace);

            }
            LogError(sb.ToString());
        }






        public static void AuditEvent(string evt, bool success)
        {
            //TO DO for Reporting add to database!!!
            try
            {

                string strAuditLog = ConfigurationManager.AppSettings["AuditLog"];
                if (strAuditLog == "true")
                {
                    if (!System.Diagnostics.EventLog.SourceExists("CCH_AFIS_INTERFACE"))
                        System.Diagnostics.EventLog.CreateEventSource(
                                        "CCH_AFIS_INTERFACE", "Application");
                    EventLog el = new EventLog("Application");
                    el.Source = "CCH_AFIS_INTERFACE";
                    if (evt.Length > 32766)
                    {
                        if (success)
                            el.WriteEntry(evt.Substring(0, 32766), System.Diagnostics.EventLogEntryType.SuccessAudit);
                        else
                            el.WriteEntry(evt.Substring(0, 32766), System.Diagnostics.EventLogEntryType.FailureAudit);
                    }
                    else
                    {
                        if (success)
                            el.WriteEntry(evt, System.Diagnostics.EventLogEntryType.SuccessAudit);
                        else
                            el.WriteEntry(evt, System.Diagnostics.EventLogEntryType.FailureAudit);

                    }

                }

            }
            catch (Exception ex)
            {

                ErrorLog.write("unable to log to event viewer " + ex.Message);
                ErrorLog.write(evt);


            }

        }


        /*
        * name: 
        * developer:John W Tomme 
        * Date:Dec 11, 2005  
        * parameters:	string
        * returns:  void
        * description: logs Audit Event to the event viewer and places a record in the database for this audit event.
        */
        public static void AuditEvent(string evt, bool success, string conn)
        {
            //TO DO for Reporting add to database!!!
            try
            {

                string strAuditLog = ConfigurationManager.AppSettings["AuditLog"];
                if (strAuditLog == "true")
                {
                    if (!System.Diagnostics.EventLog.SourceExists("CCH_AFIS_INTERFACE"))
                        System.Diagnostics.EventLog.CreateEventSource(
                                        "CCH_AFIS_INTERFACE", "Application");
                    EventLog el = new EventLog("Application");
                    el.Source = "CCH_AFIS_INTERFACE";
                    if (evt.Length > 20000)
                    {
                        string newEVT = evt.Substring(0, 20000);
                        if (success)
                            el.WriteEntry(newEVT, System.Diagnostics.EventLogEntryType.SuccessAudit);
                        else
                            el.WriteEntry(newEVT, System.Diagnostics.EventLogEntryType.FailureAudit);
                    }
                    else
                    {
                        if (success)
                            el.WriteEntry(evt, System.Diagnostics.EventLogEntryType.SuccessAudit);
                        else
                            el.WriteEntry(evt, System.Diagnostics.EventLogEntryType.FailureAudit);

                    }
                }

                string sql = "Insert into tbAuditTrail (fdAuditTrailDate,fdAuditTrailUser,fdAuditTrailMessage) values (" +
                    "GetDate(),'CCH_AFIS_INTERFACE','" + evt.Replace("'", "''") + "')";
                CData d = new CData(conn, true);
                d.RunSQL(sql);


            }
            catch (Exception ex)
            {

                ErrorLog.write("unable to log to event viewer " + ex.Message);
                ErrorLog.write(evt);


            }

        }


        /*
       * name: 
       * developer:John W Tomme 
       * Date:Dec 11, 2005  
       * parameters:	string
       * returns:  void
       * description: logs Audit Event to the event viewer and places a record in the database for this audit event.
       */
        public static void AuditEvent(string evt, bool success, CData d)
        {
            //TO DO for Reporting add to database!!!
            try
            {
                string strAuditLog = ConfigurationManager.AppSettings["AuditLog"];
                if (strAuditLog == "true")
                {
                    if (!System.Diagnostics.EventLog.SourceExists("CCH_AFIS_INTERFACE"))
                        System.Diagnostics.EventLog.CreateEventSource(
                                        "CCH_AFIS_INTERFACE", "Application");
                    EventLog el = new EventLog("Application");
                    el.Source = "CCH_AFIS_INTERFACE";


                    if (evt.Length > 32766)
                    {
                        if (success)
                            el.WriteEntry(evt.Substring(0, 32766), System.Diagnostics.EventLogEntryType.SuccessAudit);
                        else
                            el.WriteEntry(evt.Substring(0, 32766), System.Diagnostics.EventLogEntryType.FailureAudit);
                    }
                    else
                    {
                        if (success)
                            el.WriteEntry(evt, System.Diagnostics.EventLogEntryType.SuccessAudit);
                        else
                            el.WriteEntry(evt, System.Diagnostics.EventLogEntryType.FailureAudit);

                    }


                }


                string sql = "Insert into tbAuditTrail (fdAuditTrailDate,fdAuditTrailUser,fdAuditTrailMessage) values (" +
                    "GetDate(),'CCH_AFIS_INTERFACE','" + evt.Replace("'", "''") + "')";

                d.RunSQL(sql);


            }
            catch (Exception ex)
            {

                ErrorLog.write("unable to log to event viewer " + ex.Message);
                ErrorLog.write(evt);


            }

        }


        #endregion



        

        /*
     * name: 
     * developer:John W Tomme 
     * Date:Dec 1, 2013  
     * parameters:	string
     * returns:  void
     * description: logs Audit Event to the event viewer and places a record in the database for this audit event.
     */
        public static void AddAfisWorkflowTransaction(string data,string conn,bool success, string source)
        {
            //TO DO for Reporting add to database!!!
            try
            {
                string TRANS_TYPE = "UNKNOWN";
                try
                {
                    XDocument xdoc = XDocument.Parse(data);
                    

                    foreach(var x in xdoc.Descendants("type-of-trans"))
                    {
                        TRANS_TYPE = x.Value;
                    }

                }
                catch { }

                CData d = new CData(conn, true);
                string tb = "AFIS_TRANSACTIONS";
                
                string sql = "Select * from " + tb;
                DataSet ds = new DataSet();
                ds = d.GetEmptyDataSet(sql, tb, ds, false);
                DataTable dt = ds.Tables[tb];
                DataRow dr = dt.NewRow();
                dr["TRANS_ID"] = Guid.NewGuid();
                dr["TRANS_DATE"] = DateTime.Now;
                dr["TRANS_TYPE"] = TRANS_TYPE; 
                dr["TRANS_SOURCE"] = source;
                
                dr["TRANS_TEXT"] = data;
                dr["TRANS_COMPLETE"] = success;
                

                dt.Rows.Add(dr);
                d.SaveDataTable(sql, tb, ds, false);


            }
            catch (Exception ex)
            {
                LogError(ex.Message + data);



            }

        }



        /*
     * name: 
     * developer:John W Tomme 
     * Date:Dec 11, 2005  
     * parameters:	string
     * returns:  void
     * description: logs Audit Event to the event viewer and places a record in the database for this audit event.
     */
        public static void AddStatistic(string data, bool success, string StatType, DateTime DOB, string Gender, string Race, string County, CData d, string ORI, DateTime dateArrested)
        {
            //TO DO for Reporting add to database!!!
            try
            {

                string tb = "tbStatistics";
                //string sql = "INSERT INTO tbStatistics " +
                //            "(fdStatType,fdStatDate,fdStatAccepted,fdStatDetail) " +
                //            " VALUES '$fdStatType',GetDate(),'$fdStatAccepted','$fdStatDetail')";
                string sql = "Select * from " + tb;
                DataSet ds = new DataSet();
                ds = d.GetEmptyDataSet(sql, tb, ds, true);
                DataTable dt = ds.Tables[tb];
                DataRow dr = dt.NewRow();
                dr["fdStatType"] = StatType;
                dr["fdStatDate"] = DateTime.Now;
                dr["fdStatAccepted"] = success;
                dr["fdStatDOB"] = DOB;
                if (Gender.Length > 0)
                    dr["fdStatGender"] = Gender;
                if (Race.Length > 0)
                    dr["fdStatRace"] = Race;
                if (County.Length > 0)
                    dr["fdStatCounty"] = County;
                dr["fdStatDetail"] = data;
                dr["fdStatORI"] = ORI;
                dr["fdStatDateArrested"] = dateArrested;

                dt.Rows.Add(dr);
                d.SaveDataTable(sql, tb, ds, false);


            }
            catch (Exception ex)
            {
                LogError(ex.Message + data);



            }

        }

        public static void AddCourtTrap(string data,string SID, DateTime DOB, CData d, string ORI,string citation,string fullName, DateTime dateArrested)
        {
           
            try
            {

                string tb = "AOC_TRIGGERS";
                
                string sql = "Select * from " + tb;
                DataSet ds = new DataSet();
                ds = d.GetEmptyDataSet(sql, tb, ds, false);
                DataTable dt = ds.Tables[tb];
                DataRow dr = dt.NewRow();
                dr["CourtTriggerAssigmentID"] = Guid.NewGuid();
                dr["SID"] = SID;
                dr["CitationNumber"] = citation;
                dr["FullName"] = fullName;                
                dr["DOB"] = DOB;
                dr["ORI"] = ORI;
                dr["ArrestDate"] = dateArrested;
                dr["ArrestData"] = data;
                dr["ForceTrap"] = false;
                dt.Rows.Add(dr);
                d.SaveDataTable(sql, tb, ds, false);


            }
            catch (Exception ex)
            {
                LogError(ex.Message + data);



            }

        }

        public static void AddKaresTransaction(KaresTransaction trans)
        {
            try
            {
                CCH_SWITCHEntities ctx = new CCH_SWITCHEntities();
                ctx.KaresTransactions.AddObject(trans);
                ctx.SaveChanges();


            }
            catch (Exception ex)
            {

                ErrorLog.write(ex.Message + " " + ex.StackTrace);


            }


        }

        public static void AddKaresRapsheet(KaresRapsheet trans)
        {
            try
            {
                

                CCH_SWITCHEntities ctx = new CCH_SWITCHEntities();
                var q = from c in ctx.KaresRapsheets
                        where c.TCN == trans.TCN
                        select c;
                bool matchfound = false;
                foreach (KaresRapsheet rap in q)
                {
                    matchfound = true;
                    if (trans.StateRapsheet != null)                    
                        rap.StateRapsheet = trans.StateRapsheet;
                    

                    if (trans.FBIRapsheet != null)
                        rap.FBIRapsheet = trans.FBIRapsheet;

                    if (trans.RapSheetExists.HasValue && trans.RapSheetExists == true)
                        rap.RapSheetExists = true;

                    rap.CreatedDate = DateTime.Now;
                    rap.ArchiveDate = DateTime.Now.AddDays(30);

                }

                if(!matchfound)
                    ctx.KaresRapsheets.AddObject(trans);

                ctx.SaveChanges();


            }
            catch (Exception ex)
            {

                
                LogError(ex);


            }


        }

        public static bool AddKaresRapsheetByKaresID(KaresRapsheet trans)
        {
            try
            {


                CCH_SWITCHEntities ctx = new CCH_SWITCHEntities();
                var q = from c in ctx.KaresRapsheets
                        where c.KaresID == trans.KaresID
                        select c;
                bool matchfound = false;
                foreach (KaresRapsheet rap in q)
                {
                    matchfound = true;
                    if (trans.StateRapsheet != null)
                    {
                        rap.StateRapsheet = trans.StateRapsheet;
                        if (rap.TCN.StartsWith("E"))
                            rap.TCN = trans.TCN;


                    }


                    if (trans.FBIRapsheet != null)
                        rap.FBIRapsheet = trans.FBIRapsheet;

                    if (trans.RapSheetExists.HasValue && trans.RapSheetExists == true)
                        rap.RapSheetExists = true;

                    rap.CreatedDate = DateTime.Now;
                    rap.ArchiveDate = DateTime.Now.AddDays(30);

                }

                if (!matchfound)
                {
                    
                    ctx.KaresRapsheets.AddObject(trans);
                }

                ctx.SaveChanges();;
                return matchfound;


            }
            catch (Exception ex)
            {


                LogError(ex);
                return false;

            }


        }

        public static void UpdateStatistic(string TCN, CData d)
        {
          string  strTCN = TCN.Trim();
          int k = strTCN.Length;

          string sql = "update tbStatistics set fdStatAccepted=1 where substring(fdstatdetail,1," + k + ")='" + strTCN + "'";

          
          d.RunSQL(sql);


        }

        public static void CacheMessage(string TCN, string Message, CData d)
        {
            try
            {
                DataSet ds = new DataSet();

                string sql = string.Format("Select * from tbMessageCache where TCN = '{0}'", TCN);

                ds = d.PopulateDataSet(sql, "Messages", ds);

                DataTable dt = ds.Tables[0];

                DataRow dr = null;
                bool newRow = false;
                if (dt.Rows.Count > 0)
                {
                    dr = dt.Rows[0];
                }
                else
                {
                    dr = dt.NewRow();
                    dr[0] = TCN;

                }
                dr[1] = Message;
                dr[2] = DateTime.Now;

                if (newRow)
                    dt.Rows.Add(dr);


                d.SaveDataTable(sql, "Messages", ds, false);
            }
            catch (Exception ex)
            {

                LogError(ex.Message + ex.StackTrace);

            }
        }


        public static string GetCacheMessage(string TCN, CData d)
        {
            try
            {
                DataSet ds = new DataSet();

                string sql = string.Format("Select * from tbMessageCache where TCN = '{0}'", TCN);

                ds = d.PopulateDataSet(sql, "Messages", ds);

                DataTable dt = ds.Tables[0];

                
                if (dt.Rows.Count == 0)
                {
                    return string.Empty;
                }
                else
                {
                    string ret = Convert.ToString(dt.Rows[0][1]);
                    return ret;

                }
            }
            catch (Exception ex)
            {

                LogError(ex.Message + ex.StackTrace);
                return string.Empty;

            }
        }



        /*
       * name: 
       * developer:John W Tomme 
       * Date:Dec 14, 2005  
       * parameters:	string
       * returns:  string
       * description: Converts from a 64bit encoded string
       */
        public static string base64Decode(string data)
        {
            try
            {
                System.Text.UTF8Encoding encoder = new System.Text.UTF8Encoding();
                System.Text.Decoder utf8Decode = encoder.GetDecoder();

                byte[] todecode_byte = Convert.FromBase64String(data);
                int charCount = utf8Decode.GetCharCount(todecode_byte, 0, todecode_byte.Length);
                char[] decoded_char = new char[charCount];
                utf8Decode.GetChars(todecode_byte, 0, todecode_byte.Length, decoded_char, 0);
                string result = new String(decoded_char);
                return result;
            }
            catch (Exception e)
            {
                throw new Exception("Error in base64Decode" + e.Message);
            }
        }


        /*
        * name: 
        * developer:John W Tomme 
        * Date:Dec 14, 2005  
        * parameters:	string
        * returns:  string
        * description: Converts to 64bit encoded string
        */
        public string base64Encode(string data)
        {
            try
            {
                byte[] encData_byte = new byte[data.Length];
                encData_byte = System.Text.Encoding.UTF8.GetBytes(data);
                string encodedData = Convert.ToBase64String(encData_byte);
                return encodedData;
            }
            catch (Exception e)
            {
                throw new Exception("Error in base64Encode" + e.Message);
            }
        }

        //method template
        /*
         * 
         * 
         * 
         *  /*
               * name: 
               * developer:John W Tomme 
               * Date:July 11, 2006  
               * parameters:	DataSet , CData , out bool
                 * * returns:  DataSet
               * description: Accepts Raw Data from AOC returns new DataSet containing acquired data from CCH System regarding this Citation.
                 * out parameter bool true or false whether it is valid.
               */
        private void SaveForEvaluation(CData d, DataSet ds, string reason)
        {

            try
            {
                StringWriter sw = new StringWriter();
                ds.WriteXml(sw);



                DataSet ds2 = new DataSet();
                string sql = "Select * from tbAOCRefusedDispositions";
                ds2 = d.GetEmptyDataSet(sql, "Dispositions", ds2, false);
                DataTable dt = ds2.Tables["Dispositions"];
                DataRow dr = dt.NewRow();

                dr[1] = DateTime.Now;
                dr[2] = sw.ToString();
                dr[3] = reason;
                dt.Rows.Add(dr);
                d.SaveDataTable(sql, "Dispositions", ds2, false);
                Utilities.AuditEvent("Disposition Item is in validation\n " + reason, true, d);

            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }




        private static void holdDispositionEvaluation(DataSet ds, CData d, CData dSwitch, string reason)
        {

            try
            {
                //check SID
                DataRow dr = ds.Tables["case"].Rows[0];
                string SID;
                extractSidFromAoc(ds, out SID);
                LogEvent("Found SID:" + SID);
                DataSet dsCCH = new DataSet();
                bool bExists = false;
                dsCCH = getOffenderBySid(ds, dsCCH, d, SID, out bExists);
                LogEvent(SID + " Exists?:" + bExists);
                if (!bExists)
                {
                    DateTime DOB;
                    if (dr.Table.Columns.Contains("cnet_dob"))
                        DOB = Convert.ToDateTime(dr["cnet_dob"]);
                    else
                        DOB = DateTime.Now.AddYears(-18);
                    string LastName;
                    string FirstName;
                    extractNameFromAOC(ds, out LastName, out FirstName);
                    LogEvent("Looking for name " + LastName + ", " + FirstName);


                    string mpi = getOffenderByNameDob(d, LastName, FirstName, DOB, out bExists);

                    LogEvent("Found MPI is " + mpi);



                }
                //finally check to make sure there are actually charges left.
                //if all the charges have been extracted then discard this dispo
                DataTable dtCharge = ds.Tables["charge"];
                if (dtCharge.Rows.Count == 0)
                {
                    bExists = false;
                    AuditEvent("No Acceptable Charges Disposition Discarded " + SID, false, dSwitch.oSQLConn.ConnectionString);
                    return;
                }

                if (bExists)
                {
                    //SaveForEvaluation(dSwitch,ds);
                    SaveDispositionforEval(ds, dSwitch, reason);
                }
                else
                {
                    AuditEvent("Unable to verify Offender " + SID, false, dSwitch.oSQLConn.ConnectionString);

                }



            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }

        private static DataRow SaveDispositionforEval(DataSet ds, CData dSwitch, string reason)
        {

            string table = "Dispositions";

            DataSet ds2 = new DataSet();
            string sql = "Select * from tbAOCRefusedDispositions";
            ds2 = dSwitch.GetEmptyDataSet(sql, table, ds2, false);
            DataTable dt = ds2.Tables[table];
            DataRow dr = dt.NewRow();
            StringWriter sw = new StringWriter();
            ds.WriteXml(sw);
            dr[1] = DateTime.Now;
            dr[2] = sw.ToString();
            dr[3] = reason;
            dt.Rows.Add(dr);
            dSwitch.SaveDataTable(sql, table, ds2, false);
            Utilities.LogEvent(dSwitch.oSQLConn.ConnectionString);
            Utilities.AuditEvent("Item is in validation\n " + reason, true, dSwitch);

            return dr;
        }

        public static void SaveDispositionXMLforEval(string xml, string conn, string reason, string citation)
        {
            try
            {
                string table = "Dispositions";
                CData dSwitch = new CData(conn, true);
                DataSet ds2 = new DataSet();
                string sql = string.Format("Select * from tbAOCRefusedDispositions where fdCitationNumber = '{0}'", citation);
                ds2 = dSwitch.PopulateDataSet(sql, table, ds2);
                DataTable dt = ds2.Tables[table];
                DataRow dr = null;
                bool newrow = false;
                if (dt.Rows.Count == 0)
                {
                    newrow = true;
                    dr = dt.NewRow();
                }
                else
                    dr = dt.Rows[0];

                dr["fdRefusedDispositionDate"] = DateTime.Now;
                dr["fdRefusedDispositionXML"] = xml;
                dr["fdRefusedDispositionFieldReason"] = reason;
                dr["fdCitationNumber"] = citation;
                if(newrow)
                    dt.Rows.Add(dr);
                dSwitch.SaveDataTable(sql, table, ds2, false);
                Utilities.LogEvent(dSwitch.oSQLConn.ConnectionString);
                Utilities.AuditEvent("Item is in validation\n " + reason, true, dSwitch);
            }
            catch (Exception ex)
            {
                AuditEvent(ex.Message + ex.StackTrace, false);

            }
           
        }

        private static void extractNameFromAOC(DataSet ds, out string LastName, out string FirstName)
        {
            DataTable dt = ds.Tables["case"];
            DataRow dr = dt.Rows[0];
            string strName = Convert.ToString(dr["cnet_fullname"]);
            char[] splitChars = new char[] { ',', ' ' };
            string[] names = strName.Split(splitChars);
            LastName = names[0];
            FirstName = names[1];
        }

        private static void extractNameDOBFromAOC(DataSet ds, out string LastName, out string FirstName, out DateTime DOB)
        {
            DataTable dt = ds.Tables["case"];
            DataRow dr = dt.Rows[0];
            string strName = Convert.ToString(dr["cnet_fullname"]);
            char[] splitChars = new char[] { ',', ' ' };
            string[] names = strName.Split(splitChars);
            LastName = names[0];
            FirstName = names[1];
            DOB = Convert.ToDateTime(dr["cnet_dob"]);
        }


        public static bool processVerifySid(string file_path, CData d, string templateLocation, string path)
        {

            LogEvent("Start Process Dispo");
            SqlDataReader drd = null;
            bool sidChanged = false;
            try
            {

                DataSet ds = new DataSet();
                LogEvent("Reading XML");
                ds.ReadXml(file_path);
                LogEvent("XML Read");

                string SID = "";
                Utilities.extractSidFromAoc(ds, out SID);

                LogEvent("SID Extracted:" + SID);
                //look up sid in ExpungedLog first fix this at the beginning
                string sql = "Select * from ExpungedLog Where SID = '" + SID + "' and RSN = 'CONSOLIDATED'";
                drd = d.GetDataReader(sql);
                if (drd.HasRows)
                {
                    drd.Read();
                    string COM = Convert.ToString(drd["COM"]);
                    string newSID = COM.Replace("CONSOLIDATED WITH ", "");
                    string newFile = Utilities.buildAocSidResponse(newSID, SID, templateLocation, path);
                    DataTable dt = ds.Tables["case"];
                    DataRow dr = dt.Rows[0];
                    dr["cnet_sid"] = newSID;
                    dr.AcceptChanges();
                    dt.AcceptChanges();
                    ds.AcceptChanges();
                    ds.WriteXml(file_path);
                    sidChanged = true;

                }
                drd.Close();
                LogEvent("Sid Changed:" + sidChanged);
                return sidChanged;

            }
            catch (Exception ex)
            {

                LogError(" Process Verify Sid " + ex.Message);
                if (drd != null)
                {
                    if (!drd.IsClosed)
                        drd.Close();

                }
                return sidChanged;
            }


        }





        public static void extractSidFromAoc(DataSet ds, out string SID)
        {
            DataTable dt = ds.Tables["case"];
            DataRow dr = dt.Rows[0];

            SID = Convert.ToString(dr["cnet_sid"]);
            SID = SID.Replace("KY", "");
            SID = SID.PadLeft(8, '0');
        }





        //method template
        /*
         * 
         * 
         * 
         *  /*
               * name: getOffenderBySid
               * developer:John W Tomme 
               * Date:July 11, 2006  
               * parameters:	DataSet , CData, string, out bool
                 * * returns:  DataSet
               * description: 
                 * 
               */
        private static DataSet getOffenderBySid(DataSet ds, DataSet dsReturn, CData d, string SID, out bool exists)
        {
            string sql = "";
            try
            {
                exists = false;
                sql = "Select * from CCHOffender where SID = '" + SID + "'";
                LogEvent("SQl for find CCHOffender is " + sql);

                dsReturn = d.PopulateDataSet(sql, "Offender", dsReturn);
                //1	Check the SID if its in the database as a whether expunged or not allow to got to QC else move to step 2
                if (dsReturn.Tables["Offender"].Rows.Count > 0)
                {

                    exists = true;
                }
                return dsReturn;


            }
            catch (Exception ex)
            {

                Utilities.LogError("getOffenderBySid " + ex.Message + " " + sql);
                Utilities.LogError(ex.StackTrace);
                exists = false;
                return null;
            }
        }



        //method template
        /*
         * 
         * 
         * 
         *  /*
               * name: getOffenderByMPI
               * developer:John W Tomme 
               * Date:July 11, 2006  
               * parameters:	DataSet , CData, string, out bool
                 * * returns:  DataSet
               * description: 
                 * 
               */
        private static DataSet getOffenderByMPI(DataSet ds, CData d, string MPI, out bool exists)
        {

            try
            {
                exists = false;
                string sql = "Select * from CCHOffender where MPI = '" + MPI + "'";
                ds = d.PopulateDataSet(sql, "Offender", ds);
                //1	Check the SID if its in the database as a whether expunged or not allow to got to QC else move to step 2
                if (ds.Tables["Offender"].Rows.Count > 1)
                {

                    exists = true;
                }
                return ds;


            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                exists = false;
                return null;
            }
        }





        //method template
        /*
         * 
         * 
         * 
         *  /*
               * name: getOffenderBySid
               * developer:John W Tomme 
               * Date:July 11, 2006  
               * parameters:	CData d, string last,string first,DateTime DOB, out bool exists
                 * * returns:  DataSet
               * description: 
                 * 
               */
        private static string getOffenderByNameDob(CData d, string last, string first, DateTime DOB, out bool exists)
        {
            SqlDataReader drd = null;
            string retMPI = "0";
            try
            {
                exists = false;

                //get the soundex of the lastName and firstName
                string lastSoundex = StringFunctions.GetSoundex(last, false, false);
                string firstSoundex = StringFunctions.GetSoundex(last, false, false);

                string sql = "Select * from NameIndex where LastNameCode = '" + lastSoundex + "' " +
                            " and FirstNameCode = '" + firstSoundex + "' and NameTypeCode = 'B' ";
                DataSet ds = new DataSet();
                ds = d.PopulateDataSet(sql, "NameIndex", ds);
                DataTable dtName = ds.Tables["NameIndex"];
                if (dtName.Rows.Count > 1)
                {
                    //search for the DOB for this MPINumber
                    foreach (DataRow dr in dtName.Rows)
                    {
                        string MPINumber = Convert.ToString(dr["MPINumber"]);
                        string sqlDOB = "Select * from NameDOB where MPINumber = '" + MPINumber + "'";

                        while (drd.Read())
                        {
                            DateTime CCH_DOB = Convert.ToDateTime(drd["DOB"]);
                            if (DOB == CCH_DOB)
                            {
                                retMPI = Convert.ToString(drd["MPINumber"]);
                                exists = true;
                                break;
                            }
                        }
                        drd.Close();

                    }


                }
                else
                {
                    exists = false;
                    return retMPI;


                }

                //2	Look up name and DOB. If there is a soundex match allow to go to QC else delete the message and log.
                return retMPI;


            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                if (drd != null)
                {
                    if (!drd.IsClosed)
                        drd.Close();
                }
                exists = false;
                return "";

            }
        }


        public static bool IsAllEmptyDispo(DataSet ds)
        {
            try
            {
                DataTable dt = ds.Tables["charge"];
                //looking for at least one dispo that is real
                //"******"; is an AOC Place Holder
                //so if all the dispositions are "******"; then this is All Empty
                foreach (DataRow dr in dt.Rows)
                {
                    string emptyFind = "******";
                    string curDispo = Convert.ToString(dr["chg_disp"]);
                    if (curDispo != emptyFind)
                        return false;


                }
                return true;


            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                return true;


            }

        }







        /*
         * 
         * 
         * 
         *  /*
               * name: processDisposition
               * developer:John W Tomme 
               * Date:July 1, 2006  
               * parameters:	CData, DataSet , CData
                 * * returns:  DataSet
               * description: Processes the Disposition Message for inclusion in Criminal History
         *                      Evaluation or Deletion
                 * out parameter bool true or false whether it is valid.
               */
        public static void processDisposition( DataSet ds, CData dSwitch, string swr)
        {

            try
            {

                if (IsAllEmptyDispo(ds))
                {
                    StringWriter sw = new StringWriter();
                    ds.WriteXml(sw);
                    AuditEvent("No Charges have dispositions. Dropping Disposition " + sw.ToString(), false);

                    return;
                }     
                try
                {
                    //extract the DOB


                    DateTime DOB_STAT = Convert.ToDateTime(ds.Tables["case"].Rows[0]["cnet_dob"]);
                    AddStatistic(swr, false, "Disposition", DOB_STAT, "", "", "AOC", dSwitch, "", DateTime.Now);
                }
                catch
                {
                }

                //holdDispositionEvaluation

             



            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }


        public static bool AOCMatchDOB(DataSet dsCCH, DateTime DOB, CData d)
        {
            bool bReturn = false;
            try
            {
                DataTable dt = dsCCH.Tables["Offender"];
                int mpi = Convert.ToInt32(dt.Rows[0]["MPINumber"]);

                string sql = " Select * from NameDOB where MPINumber = " + mpi;
                dsCCH = d.PopulateDataSet(sql, "NameDOB", dsCCH);
                DataTable dtName = dsCCH.Tables["NameDOB"];
                foreach (DataRow dr in dtName.Rows)
                {
                    DateTime dat = Convert.ToDateTime(dr["DOB"]);
                    if (DOB.CompareTo(dat) == 0)
                    {
                        bReturn = true;
                        break;
                    }
                }

            }
            catch (Exception ex)
            {

                LogError(ex.Message);
                bReturn = false;

            }

            return bReturn;


        }



        /*
      * name: extractCCHDateOfOffense(DataSet ds)
      * developer:John W Tomme 
      * Date:July 11, 2006  
      * parameters:	DataSet 
        * * returns:  DateTime
      * description: Accepts Raw Data from AOC returns new DataSet containing acquired data from CCH System regarding this Citation.
        * out parameter bool true or false whether it is valid.
      */
        public static DateTime extractCCHDateOfArrest(DataSet ds, out bool nullDate)
        {
            nullDate = false;
            try
            {
                DataTable dt = ds.Tables["ArrestCharged"];
                DataRow dr = dt.Rows[0];
                DateTime d = Convert.ToDateTime(dr["DOA"]);
                return d;

            }
            catch (Exception ex)
            {
                if (ex.Message.IndexOf("Null") > 0)
                {
                    nullDate = true;
                }
                else
                {

                    LogError("Error in CCH DOO extraction " + ex.Message);

                }
                return new DateTime(1901, 1, 1);


            }



        }

        /*
            * name: extractAOCDateOfDisposition(DataSet ds)
            * developer:John W Tomme 
            * Date:July 11, 2006  
            * parameters:	DataSet 
              * * returns:  DateTime
            * description: Accepts Raw Data from AOC returns new DataSet containing acquired data from CCH System regarding this Citation.
              * out parameter bool true or false whether it is valid.
            */
        public static DateTime extractAOCDisposition(DataSet ds)
        {
            try
            {
                DateTime dReturn = new DateTime(1901, 1, 1); ;
                DataTable dt = ds.Tables["charge"];
                foreach (DataRow dr in dt.Rows)
                {
                    try
                    {

                        string t = Convert.ToString(dr["chg_disp_date"]);
                        if (t.Length > 0)
                        {
                            DateTime d = Convert.ToDateTime(dr["chg_disp_date"]);

                            if (DateTime.Compare(d, dReturn) > 0)
                                dReturn = d;
                        }

                    }
                    catch { }

                }
                return dReturn;

            }
            catch (Exception ex)
            {
                LogError("Error in AOC Disposition Date extraction " + ex.Message);
                return new DateTime(1901, 1, 1);


            }



        }









        /*
                   * name: CheckAOCViolationCodes(DataSet ds)
                   * developer:John W Tomme 
                   * Date:July 11, 2006  
                   * parameters:	DataSet 
                     * * returns:  DateTime
                   * description: Accepts Raw Data from AOC returns new DataSet containing acquired data from CCH System regarding this Citation.
                     * out parameter bool true or false whether it is valid.
                   */
        public static bool checkAOCViolationCodes(DataSet ds, CData d)
        {
            try
            {
                DataTable dt = ds.Tables["charge"];

                foreach (DataRow dr in dt.Rows)
                {
                    SqlDataReader drd = null;
                    try
                    {

                        string t = Convert.ToString(dr["chg_uor_code"]);
                        if (t.Length == 7)
                        {
                            //Will be a 7 digit number from AOC. 
                            //The 2nd through 6th digit should be in the list of violations 
                            //in the table CTViolationCode in the field ViolCode. 
                            //If this does not exist move to Hold Evaluation
                            string testVIOL = t.Substring(1, 5);
                            string sql = "Select Count(*) as cnt from CTViolationCode where ViolCode ='" + testVIOL + "'";
                            drd = d.GetDataReader(sql);
                            if (drd.HasRows)
                            {
                                drd.Read();
                                int cnt = Convert.ToInt32(drd[0]);
                                drd.Close();
                                if (cnt == 0)
                                    return false;

                            }
                        }
                        else
                        {
                            return false;
                        }

                    }
                    catch
                    {
                        if (drd != null)
                        {
                            if (!drd.IsClosed)
                                drd.Close();


                        }
                        return false;


                    }

                }
                return true;

            }
            catch (Exception ex)
            {
                LogError("Error in Check AOC Violation Codes " + ex.Message);
                return false;


            }



        }





        /*
                   * name: CheckAOCDispositionCodes(DataSet ds)
                   * developer:John W Tomme 
                   * Date:July 11, 2006  
                   * parameters:	DataSet 
                     * * returns:  DateTime
                   * description: Accepts Raw Data from AOC returns new DataSet containing acquired data from CCH System regarding this Citation.
                     * out parameter bool true or false whether it is valid.
                   */
        public static bool checkAOCDispositionCodes(DataSet ds, CData d, out string charge)
        {

            //return true;
            bool valid = true;
            int iRow = 0;
            charge = "";
            try
            {
                DataTable dt = ds.Tables["charge"];
                for (int x = 0; x < dt.Rows.Count; x++)
                {

                    DataRow dr = dt.Rows[x];
                    iRow++;
                    SqlDataReader drd = null;
                    try
                    {



                        if (dr["chg_disp"] != null)
                        {


                            string t = Convert.ToString(dr["chg_disp"]);
                            if (t == "GNT")
                            {
                                t = "GR";
                                dr["chg_disp"] = t;
                                dr.AcceptChanges();
                            }
                            if (t == "******")
                            {
                                if (x > 0)
                                {
                                    x--;
                                }
                                dr.Delete();
                                //LogError("Found " + t);
                            }
                            else
                            {
                                //LogError("Found " + t);
                                if (t.Trim().Length > 0)
                                {


                                    string sql = "Select Count(*) as cnt from CTCourtDisposition where CourtDispoShort ='" + t + "'";
                                    LogEvent(sql);
                                    drd = d.GetDataReader(sql);
                                    if (drd.HasRows)
                                    {
                                        drd.Read();
                                        int cnt = Convert.ToInt32(drd[0]);
                                        LogEvent(Convert.ToString(cnt));
                                        drd.Close();
                                        if (cnt == 0)
                                        {
                                            valid = false;
                                            charge = " on Charge " + Convert.ToString(iRow);
                                            LogEvent("valid false");
                                        }

                                    }
                                }
                            }
                        }
                    }
                    catch (Exception exc)
                    {
                        if (drd != null)
                        {
                            if (!drd.IsClosed)
                                drd.Close();


                        }
                        valid = false;
                        LogError(exc.Message);

                    }

                }
                ds.AcceptChanges();
                return valid;

            }
            catch (Exception ex)
            {
                LogError("Error in Check AOC Disposition Codes on Row " + iRow + " " + ex.Message);
                return false;


            }



        }

        /*
       * name: 
       * developer:John W Tomme 
       * Date:Dec 11, 2005  
       * parameters:	DataSet , CData , out bool
         * * returns:  DataSet
       * description: Accepts Raw Data from AOC returns new DataSet containing acquired data from CCH System regarding this Citation.
         * out parameter bool true or fa
         * 
         * lse whether it is valid.
       */
        public static DataSet ValidCitation(DataSet ds, CData d, out bool bValid, out string ChargeNumber)
        {
            bValid = true;
            //extract the SID


            try
            {
                //extract the Citation Number
                //make sure that the citation is 9 chars
                ChargeNumber = "1";
                DataTable dt = ds.Tables["charge"];
                LogEvent("Charge DataTable obtained");
                string citationWhere = "";
                //there may be multiple rows with the citation but it should be the same number so we will look at the
                //the first row
                //if (dt.Rows.Count > 0)
                DataSet dsCCH = new DataSet();
                int ChargeCount = 0;
                string currentCitation = "";

                string[] citations = new string[dt.Rows.Count];
                string[] ChargeNumbers = new string[dt.Rows.Count];

                string sql = "";

                //foreach (DataRow dr in dt.Rows)
                for (int x = 0; x < dt.Rows.Count; x++)
                {
                    DataRow dr = dt.Rows[x];
                    ChargeCount++;
                    ChargeNumber = Convert.ToString(ChargeCount);

                    //pad the front of the citation with the year of the offense
                    // 2006 gets padded with 6

                    DateTime chg_date = Convert.ToDateTime(dr["chg_date"]);


                    string citPad = getCitationCheckPrefix(chg_date);
                    int citCheck = Convert.ToInt32(citPad);
                    if (citCheck == 0)
                    {
                        citCheck = 9;
                    }
                    else
                    {
                        citCheck--;
                    }

                    string citation = Convert.ToString(dr["chg_cit_num"]);
                    if (citation.Length == 0)
                        citation = currentCitation;

                    if (citation.Length == 0)
                    {
                        bValid = false;
                        AuditEvent("First Citation is empty ", false);
                        return null;
                    }
                    else
                    {
                        currentCitation = citation;
                    }
                    citation = citation.PadRight(7, '-');
                    citations[x] = citation;
                    ChargeNumbers[x] = Convert.ToString(dr["charge_id"]);

                    //save performance on the sql server if we already have this citation in the where clause
                    //do not repeat the criteria
                    if (citationWhere.IndexOf(citation) < 1)
                    {
                        if (citationWhere.Length > 0)
                            citationWhere += " or ";
                        else
                            citationWhere += " where ";

                        citationWhere += " a.Citation Like '[0-9]" + citation + "_' ";
                    }

                }

                string SID = "";
                extractSidFromAoc(ds, out SID);

                sql = "Select a.* from Offense a " +
                        " Inner Join CCHOffender b on b.PIDNumber = a.PIDNumber " +
                        citationWhere +
                        " and b.SID = '" + SID + "'";

                LogEvent("Obtaining Data Set with " + sql);
                dsCCH = d.PopulateDataSet(sql, "Offense", dsCCH);
                LogEvent("Obtained Data Set with " + sql);


                DataTable dtOffense = dsCCH.Tables["Offense"];




                //loop through the Charge Rows and make sure that the citation is in the list

                //DataRow drCharge = dt.Rows[i];
                // get the arrest Number from Offense and then Populate The ArrestCharged Table
                string ArrestNumber = Convert.ToString(dtOffense.Rows[0]["ArrestNumber"]);
                string PID = Convert.ToString(dtOffense.Rows[0]["PIDNumber"]);
                string sqlArrest = "Select * from ArrestCharged where PIDNumber = '" + PID + "' and ArrestNumber = '" + ArrestNumber + "'";
                LogEvent("Obtaining Data Set with " + sqlArrest);
                dsCCH = d.PopulateDataSet(sqlArrest, "ArrestCharged", dsCCH);
                string MasterCitation = "";
                for (int i = 0; i < citations.Length; i++)
                {
                    bool Check = false;

                    string temp_citation = "";
                    foreach (DataRow drOffense in dtOffense.Rows)
                    {
                        temp_citation = Convert.ToString(drOffense["Citation"]);
                        if (temp_citation.Substring(1, 7) == citations[i])
                        {
                            Check = true;
                            MasterCitation = citations[i];
                            break;
                        }
                    }
                    if (!Check)
                    {
                        if (MasterCitation.Length == 7)
                        {
                            dt.Rows[i]["chg_cit_num"] = MasterCitation;
                        }
                        else
                        {
                            bValid = false;
                            ChargeNumber = Convert.ToString(i + 1);
                            //LogError("Problem in Lin 1424 " + ChargeNumbers[i]);
                            break;

                        }
                    }
                }

                //replace any bad citations with the good ones





                if (bValid)
                    return dsCCH;
                else
                    return null;


            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                bValid = false;
                ChargeNumber = "0";
                return null;
            }
        }










        /*
      * name: 
      * developer:John W Tomme 
      * Date:Dec 14, 2005  
      * parameters:	string
      * returns:  string
      * description: does a loop to delete a file. It waits for the file lock to be removed if its being 
                        held by another thread.
      */
        public static void DeleteFile(string path)
        {

            for (int i = 0; i < 15; i++)
            {
                try
                    {

                    File.Delete(path);
                    break;

                }
                catch
                {
                    System.Threading.Thread.Sleep(500);
                }


            }



        }

        public static bool extractQuery(string path, out string dob, out string last_name,
            out string first_name,
            out string middle_name,
            out string suffix_name,
            out string TCN,
            out string strDATE)
        {
            try
            {
                dob = "";
                last_name = "";
                first_name = "";
                middle_name = "";
                suffix_name = "";
                TCN = "";
                strDATE = "";

                DataSet ds = new DataSet();
                ds.ReadXml(path);
                if (ds.Tables.Contains("header"))
                {

                    DataTable dt2 = ds.Tables[0];
                    DataRow dr2 = dt2.Rows[0];
                    if (dt2.Columns.Contains("date"))
                        strDATE = Convert.ToString(dr2["date"]);
                    if (dt2.Columns.Contains("tcn"))
                        TCN = Convert.ToString(dr2["tcn"]);
                }
                //Utilities.LogEvent(TCN);
                //ds.WriteXml(@"c:\test.xml");


                DataTable dt = ds.Tables[1];
                DataRow dr = dt.Rows[0];
                try
                {
                    if (dt.Columns.Contains("dob"))
                        dob = Convert.ToString(dr["dob"]);
                }
                catch { }

                try
                {
                    if (dt.Columns.Contains("lastName"))
                        last_name = Convert.ToString(dr["lastName"]);
                }
                catch { }
                try
                {
                    if (dt.Columns.Contains("firstName"))
                        first_name = Convert.ToString(dr["firstName"]);
                }
                catch { }
                try
                {
                    if (dt.Columns.Contains("middleName"))
                        middle_name = Convert.ToString(dr["middleName"]);
                }
                catch { }
                try
                {
                    if (dt.Columns.Contains("suffixName"))
                        suffix_name = Convert.ToString(dr["suffixName"]);
                }
                catch { }


                return true;

            }
            catch (Exception ex)
            {
                Utilities.LogError("Utilities.extractQuery:" + ex.Message);
                Utilities.LogError(ex.StackTrace);
                dob = "";
                last_name = "";
                first_name = "";
                middle_name = "";
                suffix_name = "";
                TCN = "";
                strDATE = "";
                return false;


            }



        }




        public static Dictionary<string,string> extractDictionaryQuery(string path, string[] items_array)
        {
            try
            {
                var items = items_array.ToList();
                
                Dictionary<string,string> ret = new Dictionary<string, string>();
                DataSet ds = new DataSet();
                ds.ReadXml(path);
                if (ds.Tables.Contains("header"))
                {

                    DataTable dt2 = ds.Tables[0];
                    DataRow dr2 = dt2.Rows[0];
                   

                    foreach (string s in items)
                    {
                        if (dt2.Columns.Contains(s) && ret.ContainsKey(s) == false)
                        {
                            string val = Convert.ToString(dr2[s]);
                            ret.Add(s, val);

                        }
                    }


                }
                //Utilities.LogEvent(TCN);
                //ds.WriteXml(@"c:\test.xml");


                DataTable dt = ds.Tables[1];
                DataRow dr = dt.Rows[0];
                foreach (string s in items)
                {
                    if (dt.Columns.Contains(s) && ret.ContainsKey(s) == false)
                    {
                        string val = Convert.ToString(dr[s]);
                        ret.Add(s, val);

                    }
                }
                string host = System.Net.Dns.GetHostName();
                ret.Add("HOST", host);

                return ret;

            }
            catch (Exception ex)
            {
                Utilities.LogError("Utilities.extractQuery:" + ex.Message);
                Utilities.LogError(ex.StackTrace);                
                return null;


            }



        }

        public static string buildAFISResponse(string SIDS, string TCN, string strDATE, string templatePath, string temp_path)
        {

            try
            {
                StreamReader sr = new StreamReader(templatePath + @"\_response.xml");
                string xmlString = sr.ReadToEnd();
                sr.Close();

                string SIDList = "";
                string[] list = SIDS.Split('|');
                for (int i = 0; i < list.Length; i++)
                    SIDList += "<sid>" + list[i] + "</sid>";

                xmlString = xmlString.Replace("[SIDS]", SIDList);
                xmlString = xmlString.Replace("[DATE]", strDATE);
                xmlString = xmlString.Replace("[TCN]", TCN);

                System.Guid guid = System.Guid.NewGuid();
                string newFile = temp_path + @"/" + guid.ToString() + ".xml";
                StreamWriter sw = new StreamWriter(newFile);
                sw.WriteLine(xmlString);
                sw.Close();

                return newFile;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                return "";

            }

        }




        public static string buildAocSidResponse(string GOODSID, string BADSID, string templatePath, string temp_path)
        {

            try
            {
                StreamReader sr = new StreamReader(templatePath + @"\_invalid_sid.xml");
                string xmlString = sr.ReadToEnd();
                sr.Close();




                xmlString = xmlString.Replace("[GOODSID]", GOODSID);
                xmlString = xmlString.Replace("[BADSID]", BADSID);


                System.Guid guid = System.Guid.NewGuid();
                string newFile = temp_path + @"/" + guid.ToString() + ".xml";
                StreamWriter sw = new StreamWriter(newFile);
                sw.WriteLine(xmlString);
                sw.Close();

                return newFile;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                return "";

            }

        }



        public static void sendADDSResponse(string TCN, string strDATE, string templatePath, string temp_path
            , string messageID, string sendFBI,string dnaRequired,
            string mailto, string mailfrom, string server)
        {

            try
            {
                StreamReader sr = new StreamReader(templatePath + @"\_ADDS.xml");
                string xmlString = sr.ReadToEnd();
                sr.Close();

                string host = System.Net.Dns.GetHostName();
                xmlString = xmlString.Replace("[HOST]", host);
                xmlString = xmlString.Replace("[DATE]", strDATE);
                xmlString = xmlString.Replace("[TCR]", TCN);
                xmlString = xmlString.Replace("[SENDTOFBI]", sendFBI);
                xmlString = xmlString.Replace("[DNA]", dnaRequired);
                xmlString = xmlString.Replace("[ID]", messageID);





                //MemoryStream ms = new MemoryStream(UTF32Encoding.Default.GetBytes(xmlString));

                //sendEmail(ms, mailto, mailfrom, "ADDS", TCN, server);
                XDocument xdoc = XDocument.Parse(xmlString);
                Utilities.ProcessOutboundAfisMessage(xdoc, "ADDS", TCN, mailto, mailfrom,server);




                

                Utilities.AuditEvent("ADDS Response Sent:" + xmlString,true);

            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);


            }

        }

        private static string safeGetDescendantValue(XDocument doc, string name)
        {
            string ret = string.Empty;
            try
            {
                ret = doc.Descendants(name).First().Value;
            }
            catch { }
            return ret;

        }



        public static void sendGenericResponse(XDocument xml,string messageType)
        {

            try
            {
                string host = System.Net.Dns.GetHostName();
                string tcn = safeGetDescendantValue(xml, "TCN");
                string xmlString = xml.ToString();
                //MemoryStream ms = new MemoryStream(UTF32Encoding.Default.GetBytes(xmlString));

                //sendEmail(ms, mailto, mailfrom, "APPK", tcn, server);

                Utilities.ProcessOutboundAfisMessage(xml, messageType, tcn, "","","");

                Utilities.AuditEvent(messageType + " Response Sent:" + xmlString, true);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
            }

        }


        public static void sendAPPKResponse(XDocument xml,
            string mailto, string mailfrom, string server)
        {

            try
            {                
                string host = System.Net.Dns.GetHostName();
                string tcn = safeGetDescendantValue(xml,"TCN");
                string xmlString = xml.ToString();
                //MemoryStream ms = new MemoryStream(UTF32Encoding.Default.GetBytes(xmlString));

                //sendEmail(ms, mailto, mailfrom, "APPK", tcn, server);

                Utilities.ProcessOutboundAfisMessage(xml, "APPK", tcn, mailto, mailfrom, server);

                Utilities.AuditEvent("APPK Response Sent:" + xmlString, true);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
            }

        }


        public static string TruncateTCN(XDocument xmlDescDoc)
        {
            string TCN = xmlDescDoc.Descendants("tcn").Single().Value;
            if (TCN.IndexOf("-") > 0)
            {
                string[] tokens = TCN.Split('-');
                TCN = tokens[0];
            }
            return TCN;
        }


        public static void sendCEAResponse(XDocument xml,
           string mailto, string mailfrom, string server)
        {

            try
            {

                string host = System.Net.Dns.GetHostName();
                string tcn = safeGetDescendantValue(xml, "TCN");
                string xmlString = xml.ToString();
                //MemoryStream ms = new MemoryStream(UTF32Encoding.Default.GetBytes(xmlString));

                //sendEmail(ms, mailto, mailfrom, "CEA", tcn, server);
                string MessageType = "CEA";
                if (!Utilities.ProcessOutboundAfisMessage(xml, MessageType, tcn, mailto, mailfrom, server))
                {
                    Utilities.AuditEvent(MessageType + " Response Failed to Send:" + xmlString, true);
                    return;
                }
                Utilities.AuditEvent(MessageType + " Response Sent:" + xmlString, true);


            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);


            }

        }


        public static void sendADDE(DataSet ds, string server, string templateLocation, string mailto, string temp_location, string mailfrom, string error)
        {
            try
            {

                string TCN = Convert.ToString(ds.Tables["header"].Rows[0]["tcn"]);
                string strDATE = AfisDateTimefromString(DateTime.Now);
                string messageID = System.Guid.NewGuid().ToString();
                sendADDEResponse(TCN, strDATE, templateLocation, temp_location, messageID, error, mailto, mailfrom, server);
            }
            catch (Exception ex)
            {
                LogError("Failure mail to AFIS Failure" + ex.Message);
            }
        }


        public static void sendADDSEX(string TCN, string server, string templateLocation, string mailto, string temp_location
          , string mailfrom, bool sendtoFBI, bool dnaRequired)
        {
            try
            {
                string strDATE = AfisDateTimefromString(DateTime.Now);
                string messageID = System.Guid.NewGuid().ToString();
                string FBI = "";

                string DNA = "N";

                if (sendtoFBI)
                    FBI = "Y";
                else
                    FBI = "N";

                if (dnaRequired)
                    DNA = "Y";

                sendADDSResponse(TCN, strDATE, templateLocation, temp_location, messageID, FBI,DNA, mailto, mailfrom, server);
                

            }
            catch (Exception ex)
            {
                LogError("Success mail to AFIS Failure" + ex.Message);

            }

        }




        public static void sendADDEEX(string TCN, string server, string templateLocation, string mailto, string temp_location, string mailfrom, string error)
        {
            try
            {
                string strDATE = AfisDateTimefromString(DateTime.Now);
                string messageID = System.Guid.NewGuid().ToString();
                sendADDEResponse(TCN, strDATE, templateLocation, temp_location, messageID, error, mailto, mailfrom, server);
            }
            catch (Exception ex)
            {
                LogError("Failure mail to AFIS Failure" + ex.Message);
            }
        }




        public static void sendADDEResponse(string TCN, string strDATE, string templatePath, string temp_path
            , string messageID, string error,
            string mailto, string mailfrom, string server)
        {

            try
            {
                StreamReader sr = new StreamReader(templatePath + @"\_ADDE.xml");
                string xmlString = sr.ReadToEnd();
                sr.Close();

                string host = System.Net.Dns.GetHostName();
                xmlString = xmlString.Replace("[HOST]", host);
                xmlString = xmlString.Replace("[DATE]", strDATE);
                xmlString = xmlString.Replace("[TCR]", TCN);
                xmlString = xmlString.Replace("[ERROR]", error);
                xmlString = xmlString.Replace("[ID]", messageID);


                //MemoryStream ms = new MemoryStream(UTF32Encoding.Default.GetBytes(xmlString));
                //sendEmail(ms, mailto, mailfrom, "ADDS", TCN, server);

                string MessageType = "ADDS";
                XDocument xml = XDocument.Parse(xmlString);
                if (!Utilities.ProcessOutboundAfisMessage(xml, MessageType, TCN, mailto, mailfrom, server))
                {
                    Utilities.AuditEvent(MessageType + " Error Response Failed to Send:" + xmlString, true);
                    return;
                }
                Utilities.AuditEvent(MessageType + " Error Response Sent:" + xmlString, true);

                

            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
            }

        }



        public static void sendGenericAfisResponse(string TCN, string strDATE,  string error,string messageID,
            string mailto, string mailfrom, string server, string MessageType, bool success)
        {

            try
            {



                string TrimmedTCN = TCN;
                int dashLoc = TCN.IndexOf('-');
                if(dashLoc > 0)
                    TrimmedTCN = TCN.Substring(0,dashLoc);

                string xmlString = TemplateManager.GetTeplateByType(success, MessageType);


                string host = System.Net.Dns.GetHostName();
                xmlString = xmlString.Replace("[HOST]", host);
                xmlString = xmlString.Replace("[DATE]", strDATE);
                xmlString = xmlString.Replace("[TCR]", TCN);
                xmlString = xmlString.Replace("[TCN]", TCN);
                xmlString = xmlString.Replace("[ERROR]", error);
                xmlString = xmlString.Replace("[CASEID]",TrimmedTCN);
                xmlString = xmlString.Replace("[ID]", messageID);

                
                XDocument xml = XDocument.Parse(xmlString);
                if (!Utilities.ProcessOutboundAfisMessage(xml, MessageType, TCN, mailto, mailfrom, server))
                {
                    Utilities.AuditEvent(MessageType + " Error Response Failed to Send:" + xmlString, true);
                    return;
                }
                Utilities.AuditEvent(MessageType + " Error Response Sent:" + xmlString, true);



            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
            }

        }



        public static string stripDuplicateNodeChild(string input, string nodeString)
        {



            string output = "";
            string nodeBegin = "<" + nodeString + ">";
            string nodeEnd = "</" + nodeString + ">";
            string nodeEndEmpty = "<" + nodeString + " />";
            string nodeEndEmpty2 = "<" + nodeString + "/>";
            string nodeBeginModified = "<" + nodeString + "Rec>";
            string nodeEndModified = "</" + nodeString + "Rec>";
            string nodeEndEmptyPair = nodeBegin + nodeEnd;


            //look first to see if this string has been manipulated yet
            //if so just return the input
            if (input.IndexOf(nodeBeginModified) > -1)
                return input;

            //also check to see if its not there at all
            if (input.IndexOf(nodeBegin) < 0)
                return input;
            //loop through the entire string in chunks the size of the name
            try
            {

                //now to help our algorithm's complexity just replace the one tag empty tags
                //with a tag pair
                input = input.Replace(nodeEndEmpty, nodeEndEmptyPair);
                input = input.Replace(nodeEndEmpty2, nodeEndEmptyPair);
                Utilities.LogEvent(input);
                for (int i = 0; i < input.Length; i++)
                {
                    string test = input.Substring(i, nodeBegin.Length);
                    //this is the begninning of the problem
                    if (test == nodeBegin)
                    {
                        output += nodeBeginModified;
                        // now search for the end of the record
                        //i++;
                        //look for the next begin tag
                        int iFind = input.IndexOf(nodeBegin, i + 1);
                        //check to see if the child is empty
                        int EmptyTag = input.IndexOf(nodeEndEmpty, i + 1);
                        //for debug get the string that represents our new var
                        string internalString = input.Substring(i + 1, iFind - i + 1);
                        //ok now we have the child record we can leave that one;
                        iFind++;
                        //find its end tag
                        iFind = input.IndexOf(nodeEnd, iFind);
                        iFind++;


                        //now find the parents end tag
                        iFind = input.IndexOf(nodeEnd, iFind);
                        //out put the data between the two tags
                        int iLength = iFind - i - nodeBegin.Length;
                        string temp = input.Substring(i + nodeBegin.Length, iLength);
                        output += temp;
                        //current Position + Length of good content + the length of the faulty end
                        i = i + nodeBegin.Length + temp.Length + nodeEnd.Length;
                        output += nodeEndModified;
                        iFind = input.IndexOf(nodeBegin, i + 1);
                        if (iFind == -1)
                        {
                            output += input.Substring(i);
                            break;
                        }
                    }
                    else
                    {
                        output += input.Substring(i, 1);
                    }
                }
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message);
                LogEvent(ex.StackTrace);
                LogEvent(input);
                return input;
            }


            return output;



        }

        public static DataSet getArrestFromFile(string path)
        {

            System.Data.DataSet ds = new System.Data.DataSet();
            try
            {
                Utilities.LogEvent("Inside getArrestFromFile");
                StreamReader sr = new StreamReader(path);
                string xmlString = sr.ReadToEnd();
                xmlString = stripDuplicateNodeChild(xmlString, "miscNo");
                System.IO.StringReader str = new System.IO.StringReader(xmlString);
                ds.ReadXml(str);
                sr.Close();


                string tempPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                path = tempPath.Substring(0, tempPath.LastIndexOf(@"\"));
                string filePath = path + @"\_ADDR.xml";
                //now we need to clean up the DataSet to make sure it has everything we are looking for 
                DataSet sourceCheck = new DataSet();
                sourceCheck.ReadXml(filePath);
                ds = Utilities.SyncDataSet(sourceCheck, ds);

            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }



            return ds;



        }

        public static string AfisDateTimefromString(DateTime d)
        {
            try
            {
                string strReturn = d.ToString("yyyyMMdd", DateTimeFormatInfo.InvariantInfo);
                return strReturn;
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                return "";
            }


        }



        public static string getCitationCheckPrefix(DateTime d)
        {
            try
            {
                string strReturn = d.ToString("yyyy", DateTimeFormatInfo.InvariantInfo);
                strReturn = strReturn.Substring(3, 1);
                return strReturn;
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                return "";
            }


        }


        public static DateTime getDatefromAfisString(string d)
        {
            if (d.Length == 0)
                return DateTime.Now;

            try
            {
                //Utilities.LogEvent("Line 456");
                string year = d.Substring(0, 4);
                string month = d.Substring(4, 2);
                string day = d.Substring(6, 2);
                //Utilities.LogEvent("Line 460");
                string retDate = month + "/" + day + "/" + year;
                //Utilities.LogEvent("Line 462: retDate:" + retDate );
                DateTime dReturn = DateTime.Parse(retDate);
                //Utilities.LogEvent("Line 464");
                //LogEvent(dReturn.ToShortDateString());
                return dReturn;
            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                return DateTime.Now;

            }


        }


        public static bool EvalViolation(DataSet ds, CData d)
        {
            try
            {
                DataTable dt = ds.Tables["charge"];

                DataSet dsLookup = new DataSet();
                dsLookup = d.PopulateDataSet("Select * from tbViolationEvals", "Evals", dsLookup);
                DataTable dtLookup = dsLookup.Tables["Evals"];

                foreach (DataRow dr in dt.Rows)
                {
                    string violation = Convert.ToString(dr["violationNo"]);
                    string filter = "fdViolationCode = '" + violation + "'";
                    DataRow[] rows = dtLookup.Select(filter);
                    if (rows.Length > 0)
                    {
                        return true;
                    }


                }
                return false;

            }
            catch (Exception ex)
            {
                LogError(ex.Message + ex.StackTrace);
                return false;
            }




        }


        public static bool FBIViolation(DataSet ds, CData d)
        {
            try
            {
                DataTable dt = ds.Tables["charge"];

                DataSet dsLookup = new DataSet();
                dsLookup = d.PopulateDataSet("Select * from tbViolationNoFBI", "Viols", dsLookup);
                DataTable dtLookup = dsLookup.Tables["Viols"];

                foreach (DataRow dr in dt.Rows)
                {

                    string violation = Convert.ToString(dr["violationNo"]);
                    string filter = "fdViolationCode = '" + violation + "'";
                    DataRow[] rows = dtLookup.Select(filter);
                    if (rows.Length > 0)
                    {
                        return true;
                    }


                }
                return false;

            }
            catch (Exception ex)
            {
                LogError(ex.Message + ex.StackTrace);
                return false;
            }




        }



        public static void CacheForJMS(DataSet ds, string conn)
        {
            try
            {
                CData d = new CData(conn, true);
                d.oSQLConn.Open();
                SqlCommand cmd = d.oSQLConn.CreateCommand();

                string procName = "InsertArrestDocument";
                cmd.CommandText = procName;
                cmd.CommandType = CommandType.StoredProcedure;
                StringWriter sw = new StringWriter();
                ds.WriteXml(sw);

                cmd.Parameters.AddWithValue("@aDDRXML", sw.ToString());
                string ori = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["ori_fingerprinting_agency"]);

                SqlParameter par1 = cmd.Parameters.Add("@arrestDocumentID", SqlDbType.Int);
                par1.Direction = ParameterDirection.Output;

                cmd.Parameters.AddWithValue("@arrestingORI", ori);
                cmd.Parameters.AddWithValue("@dateCreated", DateTime.Now);
                cmd.Parameters.Add("@dateRetrieved", SqlDbType.DateTime);
                cmd.ExecuteScalar();
                int iReturn = Convert.ToInt32(cmd.Parameters["@arrestDocumentID"].Value);
                AuditEvent("Data added to JMS_CACHE " + sw.ToString(), true);

            }
            catch (Exception ex)
            {
                LogError(ex.Message);
            }






        }



        public static bool EvalORI(DataSet ds, CData d)
        {
            try
            {
                DataTable dt = ds.Tables["descriptor-data"];

                DataSet dsLookup = new DataSet();
                dsLookup = d.PopulateDataSet("Select * from tbORIEvals", "Viols", dsLookup);
                DataTable dtLookup = dsLookup.Tables["Viols"];

                foreach (DataRow dr in dt.Rows)
                {
                    string ori = Convert.ToString(dr["ori"]);
                    string filter = "fdORICode = '" + ori + "'";
                    DataRow[] rows = dtLookup.Select(filter);
                    if (rows.Length > 0)
                    {
                        return true;
                    }


                }
                return false;

            }
            catch (Exception ex)
            {
                LogError(ex.Message + ex.StackTrace);
                return false;
            }




        }





        public static bool SaveNewArrest(DataSet ds, string conn, out string error, string identity, string connSwitch)
        {
            error = "";
            CData d = new CData(conn, true);
            //SqlTransaction sTrans = d.oSQLConn.BeginTransaction();
            try
            {


                DataRow descriptorTable = ds.Tables["descriptor-data"].Rows[0];
                int pid = 0;
                int mpi = 0;
                Utilities.LogEvent("PID is " + Convert.ToString(pid));
                string SID = Utilities.GetFieldValue(descriptorTable, "sidNo").ToUpper();

                SID = SID.Replace("KY", "");
                if (SID.Length < 8)
                {
                    int zeroCount = 8 - SID.Length;
                    for (int x = 0; x < zeroCount; x++)
                    {
                        SID = "0" + SID;
                    }

                }
                LogEvent("SID is " + SID);
                string sql = "Select * from CCHOffender where SID = '" + SID + "'";
                DataSet dsNewData = new DataSet();
                d.PopulateDataSet(sql, "CCHOffender", dsNewData);
                //look for the SID first
                DataTable dt = dsNewData.Tables["CCHOffender"];
                DataRow dr;
                string dnaAvailable = Utilities.GetFieldValue(descriptorTable, "dnaAvailable");
                if (dnaAvailable.Length > 1)
                    dnaAvailable = dnaAvailable.Substring(0, 1);
                //string FBI = Convert.ToString(descriptorTable[0]); //FBI
                Utilities.LogEvent("PID is " + Convert.ToString(pid));
                //create the main Offender Record
                if (dt.Rows.Count == 0)
                {
                    //create a new row
                    dr = dt.NewRow();
                    pid = d.getMaxID("CCHOffender", "PIDNumber");
                    mpi = d.getMaxID("CCHOffender", "MPINumber");
                    Utilities.LogEvent(Convert.ToString(mpi) + " is mpi");
                    dr[0] = pid;
                    dr[1] = SID;
                    dr[2] = mpi;
                    //dr[3] = truncateDataField(FBI,dt,3); //removed per Robert Rogers
                    dr[14] = truncateDataField(dnaAvailable, dt, 14);
                    dr[9] = DateTime.Now; //EnterDateTime
                    dr[10] = truncateDataField(identity, dt, 10);  //EnterUserID
                    dt.Rows.Add(dr);
                }
                else
                {
                    dr = dt.Rows[0];

                    mpi = Convert.ToInt32(dr[2]);
                    pid = Convert.ToInt32(dr[0]);

                    //dr[3] = truncateDataField(FBI, dt, 3);
                    dr[14] = truncateDataField(dnaAvailable, dt, 14);
                    dr[9] = DateTime.Now; //EnterDateTime
                    dr[10] = identity; //EnterUserID

                }
                Utilities.LogEvent("PID is " + Convert.ToString(pid));
                //save that table

                Utilities.LogEvent("PID is " + Convert.ToString(pid));
                //Various Fields Such as SSN Date of Birth etc

                savePeopleIndex(d, descriptorTable, mpi);

                saveNamePropertyInfo(ds, d, descriptorTable, mpi);




                d.SaveDataTable(sql, "CCHOffender", dsNewData, false);
                //Address information
                saveAddressInfo(ds, d, pid, identity);

                //Scars Marks and Tatoos
                saveSMT(ds, d, mpi);

                //NameIndex Info get the MNI NUmber for use in the next section
                string NameUsedMNINumber = saveNameIndex(d, descriptorTable, mpi);
                // saveAliasInfo
                saveAlias(ds, d, mpi);


                //look to see if there is a citation number if no violation this is a class_d
                DataTable chargeTable = ds.Tables["charge"];
                DataRow chargeKeyRow = chargeTable.Rows[0];
                string citationNumber = Convert.ToString(chargeKeyRow["citationNo"]);
                //if citation Number length == 0 its a class d
                if (citationNumber.Length == 0)
                {
                    //this is then a class D


                    int iDispNumber = SaveDisposition(d, descriptorTable, pid, chargeKeyRow, SID, identity);

                    //Offense Insertion
                    string tempError = "";
                    string ORI = getOriFromAfis(ds);
                    DateTime DateArrested = getDateArrestedFromAfis(ds);
                    if (SaveFinalViolation(ds, d, pid, iDispNumber, SID, out tempError, identity))
                    {
                        //sTrans.Commit();
                        StringWriter swr = new StringWriter();
                        ds.WriteXml(swr);
                        string DOB = Convert.ToString(descriptorTable["dob"]);
                        DateTime dDOB = getDatefromAfisString(DOB);

                        AddStatistic(swr.ToString(), true, "CLASS D", dDOB, getGenderFromAfis(ds), getRaceFromAfis(ds), getCountyFromAfis(ds), new CData(connSwitch, true), ORI, DateArrested);
                        return true;
                    }
                    else
                    {
                        error = tempError;
                        string DOB = Convert.ToString(descriptorTable["dob"]);
                        DateTime dDOB = getDatefromAfisString(DOB);
                        AddStatistic(tempError, false, "CLASS D", dDOB, getGenderFromAfis(ds), getRaceFromAfis(ds), getCountyFromAfis(ds), new CData(connSwitch, true), ORI, DateArrested);
                        return false;
                    }

                }
                else
                {

                    int iArrestNumber = SaveArrestCharged(d, descriptorTable, pid, NameUsedMNINumber, identity);

                    //Offense Insertion
                    string tempError = "";
                    if (SaveOffense(ds, d, pid, iArrestNumber, out tempError, identity))
                    {
                        //sTrans.Commit();
                        StringWriter swr = new StringWriter();
                        ds.WriteXml(swr);
                        string DOB = Convert.ToString(descriptorTable["dob"]);
                        DateTime dDOB = getDatefromAfisString(DOB);
                        AddStatistic(swr.ToString(), true, "Arrest", dDOB, getGenderFromAfis(ds), getRaceFromAfis(ds), getCountyFromAfis(ds), new CData(connSwitch, true), getOriFromAfis(ds), getDateArrestedFromAfis(ds));
                        return true;

                    }
                    else
                    {
                        error = tempError;
                        string DOB = Convert.ToString(descriptorTable["dob"]);
                        DateTime dDOB = getDatefromAfisString(DOB);
                        //AddStatistic(tempError, false, "Arrest", dDOB, "", "", "", new CData(connSwitch, true));
                        AddStatistic(tempError, false, "Arrest", dDOB, getGenderFromAfis(ds), getRaceFromAfis(ds), getCountyFromAfis(ds), new CData(connSwitch, true), getOriFromAfis(ds), getDateArrestedFromAfis(ds));
                        return false;
                    }
                }

            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                error = "Interface System Error";
                //sTrans.Rollback();
                return false;
            }


        }

        private static void saveAlias(DataSet ds, CData d, int mpi)
        {
            try
            {
                DataTable dtAlias = ds.Tables["alias"];
                foreach (DataRow drAlias in dtAlias.Rows)
                {

                    string SOC = Convert.ToString(drAlias["aliasSSN"]);
                    //9 Length
                    if (SOC.Length == 9)
                        SaveNameProperty("SOC", trimString(SOC, 9), mpi, d, true);

                    //DOB
                    string DOB = Convert.ToString(drAlias["aliasdob"]);
                    if (DOB.Length == 8)
                        SaveNameProperty("DOB", DOB, mpi, d, true);

                    string LastAlias = Convert.ToString(drAlias["aliasLast"]);
                    if (LastAlias.Length > 0)
                    {
                        string tempMNI = saveNameIndex(d, drAlias, mpi);
                    }


                }
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                LogError(ex.StackTrace);

            }

        }

        private static bool SaveOffense(DataSet ds, CData d, int pid, int iArrestNumber, out string error, string identity)
        {
            error = "";
            try
            {
                if (iArrestNumber > 0)
                {
                    //loop through the Offenses and Insert them into the Database
                    DataTable dtCharge = ds.Tables["charge"];
                    DataSet dsOffense = new DataSet();
                    string dateArrested = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["dateArrested"]);
                    string controlFirst = dateArrested.Substring(3, 1);
                    string controlLast = "2";

                    string sqlOffense = "Select * from Offense";
                    dsOffense = d.GetEmptyDataSet(sqlOffense, "Offense", dsOffense, false);
                    DataTable dtOffense = dsOffense.Tables["Offense"];
                    int ChargeNumber = 0;
                    foreach (DataRow drCharge in dtCharge.Rows)
                    {

                        ChargeNumber++;

                        string ViolCode = Convert.ToString(drCharge["violationNo"]);

                        string COM = Convert.ToString(drCharge["arrestOLiteral"]);


                        string Counts = Convert.ToString(drCharge["num_counts"]);


                        Utilities.LogEvent(Counts + " is Counts");
                        if (Counts == "")
                            Counts = "1";

                        string Citation = Convert.ToString(drCharge["citationNo"]);
                        Citation = controlFirst + Citation + controlLast;

                        string DOO = Convert.ToString(drCharge["doo"]);

                        string ASCF = Convert.ToString(drCharge["codeASCF"]);

                        string PoliceCase = Convert.ToString(drCharge["caseNo"]);

                        DataRow drOffense = dtOffense.NewRow();
                        drOffense["PIDNumber"] = pid;
                        drOffense["ArrestNumber"] = iArrestNumber;
                        drOffense["OffenseNumber"] = d.getMaxID(Convert.ToString(pid), "OffenseNumber");
                        drOffense["ChargeNumber"] = ChargeNumber;
                        drOffense["DOO"] = getDatefromAfisString(DOO);
                        Utilities.LogEvent("ViolCode is here");
                        if (ViolCode.Length > 0)
                            drOffense["ViolCode"] = truncateDataField(ViolCode, dtOffense, "ViolCode");
                        else
                            drOffense["ViolCode"] = truncateDataField("N/A", dtOffense, "ViolCode");

                        drOffense["Counts"] = Counts;

                        if (ASCF.Length > 0)
                            drOffense["ASCF"] = ASCF;
                        else
                            drOffense["ASCF"] = "0";
                        //6 2

                        drOffense["PoliceCase"] = truncateDataField(PoliceCase, dtOffense, "PoliceCase");
                        //drOffense["COM"] = truncateDataField(COM, dtOffense, "COM");
                        drOffense["EnterDateTime"] = DateTime.Now;
                        drOffense["EnterUserID"] = identity;
                        drOffense["UpdateDateTime"] = DateTime.Now;
                        drOffense["UpdateUserID"] = identity;



                        //Check to see if Citation already exists
                        string sqlCitation = sqlOffense + " where Citation = '" + Citation + "'";
                        SqlDataReader drCitation = d.GetDataReader(sqlCitation);
                        bool goodCitation = true;
                        if (drCitation.HasRows)
                            goodCitation = false;

                        drCitation.Close();
                        if (Citation.Length == 9 && goodCitation)
                        {
                            drOffense["Citation"] = Citation;

                        }
                        else
                        {
                            string comment = "";
                            if (!goodCitation)
                                comment = "DUPLICATE CITATION: " + Citation;

                            if (Citation.Length > 9)
                            {
                                comment += "INVALID CITATION FORMAT: " + Citation;
                                drOffense["Citation"] = Citation.Substring(0, 9);
                            }
                            else
                            {
                                drOffense["Citation"] = Citation;

                            }

                            drOffense["COM"] = comment;
                            //LogError("Bad Citation Number:" + Citation + " Offense Dropped");
                        }

                        dtOffense.Rows.Add(drOffense);


                    }



                    if (d.SaveDataTable(sqlOffense, "Offense", dsOffense, false))
                    {
                        Utilities.LogEvent("Offense added for PID:" + Convert.ToString(pid));
                    }
                    else
                    {
                        error = "Unable to save Offense Contact Support";
                        return false;

                    }


                }
                else
                {
                    Utilities.LogError("No Arrest Number");
                    error = "No Arrest Number Acquired";
                    return false;

                }
            }
            catch (Exception InnerEx)
            {
                Utilities.LogError(InnerEx.Message);
                error = "System Error in Saving Offense";
                return false;

            }
            return true;
        }



        private static bool SaveFinalViolation(DataSet ds, CData d, int pid, int iDSPNumber, string sid, out string error, string identity)
        {
            error = "";
            try
            {
                if (iDSPNumber > 0)
                {
                    //loop through the FinalViolations and Insert them into the Database
                    DataTable dtCharge = ds.Tables["charge"];
                    DataSet dsFinalViolation = new DataSet();


                    int PIDNumber = pid;
                    int DSPNumber = iDSPNumber;





                    string sqlFinalViolation = "Select * from FinalViolation";
                    dsFinalViolation = d.GetEmptyDataSet(sqlFinalViolation, "FinalViolation", dsFinalViolation, false);
                    DataTable dtFinalViolation = dsFinalViolation.Tables["FinalViolation"];
                    int ChargeNumber = 0;
                    foreach (DataRow drCharge in dtCharge.Rows)
                    {

                        ChargeNumber++;


                        int FVNumber = d.getMaxID(Convert.ToString(pid), "FVNumber");
                        string ViolCode = "00000";
                        int ASCF = 0;
                        int Counts = 1;
                        //string Citation = sid;
                        int CourtDisposition = 27;
                        string arrestOLiteral = Convert.ToString(drCharge["arrestOLiteral"]);
                        string disposition = Convert.ToString(drCharge["disposition"]);
                        string COM = arrestOLiteral + ", " + disposition;
                        string TriedAsAdult = "N";
                        DateTime EnterDateTime = DateTime.Now;
                        string EnterUserID = identity;
                        DataRow drFinalViolation = dtFinalViolation.NewRow();


                        drFinalViolation["PIDNumber"] = PIDNumber;
                        drFinalViolation["DSPNumber"] = DSPNumber;
                        drFinalViolation["FVNumber"] = FVNumber;
                        drFinalViolation["ChargeNumber"] = ChargeNumber;
                        drFinalViolation["ViolCode"] = ViolCode;
                        drFinalViolation["ASCF"] = ASCF;
                        drFinalViolation["Counts"] = Counts;
                        //drFinalViolation["Citation"] = Citation;
                        drFinalViolation["CourtDisposition"] = CourtDisposition;
                        drFinalViolation["COM"] = COM;
                        drFinalViolation["TriedAsAdult"] = TriedAsAdult;
                        drFinalViolation["EnterDateTime"] = EnterDateTime;
                        drFinalViolation["EnterUserID"] = EnterUserID;


                        //Check to see if Citation already exists

                        //LogError("Bad Citation Number:" + Citation + " FinalViolation Dropped");

                        dtFinalViolation.Rows.Add(drFinalViolation);


                    }



                    if (d.SaveDataTable(sqlFinalViolation, "FinalViolation", dsFinalViolation, false))
                    {
                        Utilities.LogEvent("FinalViolation added for PID:" + Convert.ToString(pid));
                    }
                    else
                    {
                        error = "Unable to save FinalViolation Contact Support";
                        return false;

                    }


                }
                else
                {
                    Utilities.LogError("No Disposition Number");
                    error = "No Disposition Number Acquired";
                    return false;

                }
            }
            catch (Exception InnerEx)
            {
                Utilities.LogError(InnerEx.Message);
                error = "System Error in Saving FinalViolation";
                return false;

            }
            return true;
        }



        private static bool SaveFinalViolationFromAOC(DataSet ds, DataSet dsCCH, CData d, int pid, int iDSPNumber, string sid, out string error, string identity)
        {
            error = "";
            try
            {
                if (iDSPNumber > 0)
                {
                    //loop through the FinalViolations and Insert them into the Database

                    DataSet dsFinalViolation = new DataSet();

                    DataTable dtCharge = ds.Tables["charge"];
                    int PIDNumber = pid;
                    int DSPNumber = iDSPNumber;


                    DataTable dtOffense = dsCCH.Tables["Offense"];



                    string sqlFinalViolation = "Select * from FinalViolation Where PIDNumber = " + pid + " and DSPNumber = " + DSPNumber;
                    dsFinalViolation = d.PopulateDataSet(sqlFinalViolation, "FinalViolation", dsFinalViolation);
                    DataTable dtFinalViolation = dsFinalViolation.Tables["FinalViolation"];
                    int ChargeNumber = 0;
                    //get the max charge number for this disposition if there are none then its easy it just stays 0
                    string whereMax = " FinalViolation where DSPNumber = '" + DSPNumber + "' and PIDNumber = '" + PIDNumber + "'";
                    string fieldName = "ChargeNumber";
                    ChargeNumber = d.getMaxID(whereMax, fieldName);


                    //keep the current ChargeNumber because certain charges will not have a citation 
                    //like shock probation
                    string currentCitation = "";
                    ArrayList ChargeNumbers = new ArrayList();
                    foreach (DataRow drCharge in dtCharge.Rows)
                    {
                        string listedCharge = Convert.ToString(drCharge["charge_id"]);

                        string violation = Convert.ToString(drCharge["chg_uor_code"]);
                        bool foundRow = false;
                        violation = violation.Substring(1, 5);
                        //find the Violation if it does not exists create it

                        DataRow drFinalViolation = null;
                        foreach (DataRow drFV in dtFinalViolation.Rows)
                        {
                            string cchViolation = Convert.ToString(drFV["ViolCode"]);
                            if (cchViolation == violation)
                            {
                                drFinalViolation = drFV;
                                foundRow = true;
                                break;
                            }

                        }

                        string ViolCode;
                        int FVNumber;




                        int ASCF = 0;
                        if (violation.Length == 7)
                            ASCF = Convert.ToInt32(violation.Substring(6, 1));
                        int Counts = 1;
                        //string Citation = sid;
                        string DispoID = Convert.ToString(drCharge["chg_disp"]);

                        //discepancy between KSP and AOC Disposition Codes
                        if (DispoID == "GNT")
                            DispoID = "GR";
                        string DispoLiteral = Convert.ToString(drCharge["chg_disp_desc"]);
                        string aocCitation = Convert.ToString(drCharge["chg_cit_num"]);
                        if (aocCitation.Length == 0)
                            aocCitation = currentCitation;
                        else
                            currentCitation = aocCitation;
                        int CourtDisposition = getDispoIDByShort(d, DispoID);
                        //string arrestOLiteral = Convert.ToString(drCharge["arrestOLiteral"]);
                        //string disposition = Convert.ToString(drCharge["disposition"]);
                        string COM = DispoLiteral;
                        string TriedAsAdult = "N";
                        DateTime EnterDateTime = DateTime.Now;
                        string EnterUserID = identity;
                        //if this is amended down we need to se
                        //check to see if this is an amended charge
                        string suffixCheck = listedCharge.Substring(listedCharge.Length - 1);
                        int AmChargeNumber = 0;
                        if (IsAlpha(suffixCheck))
                        {
                            //find the matching charge
                            string prevAmendedCharge = listedCharge.Substring(0, listedCharge.Length - 1);
                            foreach (DictionaryEntry de in ChargeNumbers)
                            {
                                string key = Convert.ToString(de.Key);
                                if (key == prevAmendedCharge)
                                {
                                    AmChargeNumber = Convert.ToInt32(de.Value);
                                    break;
                                }
                            }

                        }

                        string Citation = getCCHCitationMatchFromAOC(aocCitation, dsCCH);

                        if (!foundRow)
                        {





                            drFinalViolation = dtFinalViolation.NewRow();
                            FVNumber = d.getMaxID(Convert.ToString(pid), "FVNumber");
                            ViolCode = violation;


                            drFinalViolation["PIDNumber"] = PIDNumber;
                            drFinalViolation["DSPNumber"] = DSPNumber;
                            drFinalViolation["FVNumber"] = FVNumber;

                            ChargeNumbers.Add(new DictionaryEntry(listedCharge, ChargeNumber));
                            if (AmChargeNumber > 0)
                                drFinalViolation["ChargeNumber"] = AmChargeNumber;
                            else
                                drFinalViolation["ChargeNumber"] = ChargeNumber;
                            drFinalViolation["ViolCode"] = ViolCode;
                            drFinalViolation["ASCF"] = ASCF;
                            drFinalViolation["Counts"] = Counts;
                            drFinalViolation["Citation"] = Citation;
                            drFinalViolation["EnterDateTime"] = EnterDateTime;
                            drFinalViolation["EnterUserID"] = EnterUserID;
                            drFinalViolation["TriedAsAdult"] = TriedAsAdult;


                        }

                        drFinalViolation["CourtDisposition"] = CourtDisposition;
                        drFinalViolation["COM"] = COM;





                        if (AmChargeNumber == 0)
                            ChargeNumber++;






                        if (!foundRow)
                        {
                            if (CourtDisposition > 0)
                                dtFinalViolation.Rows.Add(drFinalViolation);
                        }


                    }



                    if (d.SaveDataTable(sqlFinalViolation, "FinalViolation", dsFinalViolation, false))
                    {
                        Utilities.LogEvent("FinalViolation added for PID:" + Convert.ToString(pid));
                    }
                    else
                    {
                        error = "Unable to save FinalViolation Contact Support";
                        return false;

                    }


                }
                else
                {
                    Utilities.LogError("No Disposition Number");
                    error = "No Disposition Number Acquired";
                    return false;

                }
            }
            catch (Exception InnerEx)
            {
                Utilities.LogError(InnerEx.Message);
                error = "System Error in Saving FinalViolation";
                return false;

            }
            return true;
        }

        public static string getCCHCitationMatchFromAOC(string aocCitation, DataSet dsCCH)
        {
            string tReturn = "";
            try
            {
                DataTable dt = dsCCH.Tables["Offense"];
                foreach (DataRow drOffense in dt.Rows)
                {
                    string temp_citation = Convert.ToString(drOffense["Citation"]);
                    if (temp_citation.Substring(1, 7) == aocCitation)
                    {
                        tReturn = temp_citation;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                tReturn = "";
            }
            return tReturn;


        }

        public static int getDispoIDByShort(CData d, string shortDispo)
        {
            int iReturn = 0;
            SqlDataReader dr = null;
            try
            {
                string sql = "Select CourtDisposition from CTCourtDisposition where CourtDispoShort ='" + shortDispo + "'";
                dr = d.GetDataReader(sql);
                if (dr.HasRows)
                {
                    dr.Read();
                    iReturn = Convert.ToInt32(dr["CourtDisposition"]);
                }
                dr.Close();
            }
            catch (Exception ex)
            {
                if (dr != null)
                {
                    if (!dr.IsClosed)
                        dr.Close();

                }
                LogError("Error in getDispoIDByShort " + ex.Message);
                return iReturn;
            }

            return iReturn;


        }


        public static bool IsJuvenile(DataSet ds)
        {


            try
            {
                DateTime DOB = Utilities.getDatefromAfisString(Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["dob"]));

                DateTime DOA = Utilities.getDatefromAfisString(Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["dateArrested"]));


                bool JuvenileFlag = false;
                //we add 18 years to the result date if its newer than the arrest date it is a juvenile
                Utilities.LogEvent("DOB" + DOB.ToString() + " DOA:" + DOA.ToString());
                Utilities.LogEvent("DOB after juvenile adjustment" + DOB.AddYears(18).ToString() + " DOA:" + DOA.ToString());
                int JuvenileCompare = DateTime.Compare(DOB.AddYears(18), DOA);
                if (JuvenileCompare > 0)
                    JuvenileFlag = true;


                return JuvenileFlag;

            }
            catch (Exception ex)
            {
                //in case of an error don't take a chance return false
                LogError("from Is Juvenile " + ex.Message);
                return true;
            }





        }

        public static bool IsTestRecord(DataSet ds)
        {

            try
            {
                DataTable dt = ds.Tables["descriptor-data"];
                DataRow dr = dt.Rows[0];
                string first = Convert.ToString(dr["firstName"]);
                string last = Convert.ToString(dr["lastName"]);

                if (first.ToUpper() == "TEST" && last.ToUpper() == "TEST")
                    return true;
                else
                    return false;

            }
            catch (Exception ex)
            {

                LogError("Is Test Record" + ex.Message);
                return false;

            }





        }

        private static int SaveArrestCharged(CData d, DataRow descriptorTable, int pid, string NameUsedMNINumber, string identity)
        {
            try
            {
                //arrestCharge Data
                string PhotoSumbittedFlag = Convert.ToString(descriptorTable["photoAvailable"]);
                DateTime DOA = Utilities.getDatefromAfisString(Convert.ToString(descriptorTable["dateArrested"]));

                DateTime DOB = Utilities.getDatefromAfisString(Convert.ToString(descriptorTable["dob"]));
                string poa = Convert.ToString(descriptorTable["poa"]);

                int CourtLocation = getCountyID(poa, d);
                LogEvent("Using County ID:" + Convert.ToString(CourtLocation));
                string JuvenileFlag = "N";
                //we add 18 years to the result date if its newer than the arrest date it is a juvenile
                Utilities.LogEvent("DOB" + DOB.ToString() + " DOA:" + DOA.ToString());
                Utilities.LogEvent("DOB after juvenile adjustment" + DOB.AddYears(18).ToString() + " DOA:" + DOA.ToString());
                int JuvenileCompare = DateTime.Compare(DOB.AddYears(18), DOA);
                if (JuvenileCompare > 0)
                    JuvenileFlag = "Y";



                string ArrestingORI = Convert.ToString(descriptorTable["ori"]);
                string OFCBadge = Convert.ToString(descriptorTable["officer_badge"]);
                string AgencyName = "";
                string AgencyLocation = "";
                //this is not in the XML so we will look it up in the database
                //if no match we will place unknown in the field to satisfy the no tnull
                GetAgencyInfo(ArrestingORI, out AgencyName, out AgencyLocation, d);
                string FingerPrintingORI = Convert.ToString(descriptorTable["ori_fingerprinting_agency"]);

                string FPCReceivedFlag = "Y";
                string FPCtoFBIFlag = "Y";
                string DNACollectedFlag = Convert.ToString(descriptorTable["dnaAvailable"]);
                if (DNACollectedFlag.Length > 1)
                    DNACollectedFlag = DNACollectedFlag.Substring(0, 1);
                int iArrestNumber = d.getMaxID(Convert.ToString(pid), "ArrestNumber");
                //now increment the Arrest;

                string PalmPrintsTakenFlag = Convert.ToString(descriptorTable["palmPrintsAvailable"]);

                string OfficerName = "";




                DataSet dsArrest = new DataSet();
                string sqlArrest = "Select * from ArrestCharged";
                dsArrest = d.GetEmptyDataSet(sqlArrest, "Arrests", dsArrest, false);
                DataTable dtArrest = dsArrest.Tables["Arrests"];
                DataRow drArrest = dtArrest.NewRow();
                string DataList = "";
                foreach (DataColumn dc in dtArrest.Columns)
                {
                    DataList += dc.ColumnName + " " + Convert.ToString(dc.MaxLength) + "\n";
                }

                Utilities.LogEvent(DataList);


                drArrest["PIDNumber"] = pid;
                drArrest["ArrestNumber"] = iArrestNumber;
                drArrest["DOA"] = DOA;
                drArrest["ArrestingORI"] = ArrestingORI;
                drArrest["AgencyName"] = AgencyName;
                drArrest["AgencyLocation"] = AgencyLocation;
                drArrest["FingerprintingORI"] = FingerPrintingORI;
                drArrest["NameUsedMNINumber"] = Convert.ToInt32(NameUsedMNINumber);
                //drArrest["COM"] = "Arrest Added by CCH_INTERFACE";
                //Comment Removed per Robert Mortensen 10/17/2006
                drArrest["JuvenileFlag"] = JuvenileFlag;
                drArrest["FPCReceivedFlag"] = FPCReceivedFlag;
                drArrest["FPCtoFBIFlag"] = FPCtoFBIFlag;
                drArrest["PhotoSubmittedFlag"] = PhotoSumbittedFlag;
                drArrest["DNACollectedFlag"] = DNACollectedFlag;
                drArrest["PalmPrintsTakenFlag"] = PalmPrintsTakenFlag;
                if (OFCBadge.Length > dtArrest.Columns["OFCBadge"].MaxLength)
                    OFCBadge = OFCBadge.Substring(0, dtArrest.Columns["OFCBadge"].MaxLength);

                //added per Robert Mortensen
                if (descriptorTable.Table.Columns.Contains("officer"))
                {
                    OfficerName = Convert.ToString(descriptorTable["officer"]);
                    int ofcMPINumber = getOfficerNameIndex(d, OfficerName);
                    if (ofcMPINumber > 0)
                        drArrest["OfficerMPINumber"] = ofcMPINumber;

                }


                drArrest["OFCBadge"] = OFCBadge;
                drArrest["EnterDateTime"] = DateTime.Now;
                drArrest["CourtLoc"] = CourtLocation;
                drArrest["EnterUserID"] = identity;
                drArrest["UpdateDateTime"] = DateTime.Now;
                drArrest["UpdateUserID"] = identity;
                DataList = "";
                foreach (DataColumn dc in dtArrest.Columns)
                {
                    DataList += dc.ColumnName + ":" + Convert.ToString(drArrest[dc.ColumnName]) + "\n";
                }
                Utilities.LogEvent("New Arrest:" + DataList);
                //add the row to the table;
                dtArrest.Rows.Add(drArrest);
                //save to the database
                d.SaveDataTable(sqlArrest, "Arrests", dsArrest, false);
                return iArrestNumber;
            }
            catch (Exception ex)
            {
                Utilities.LogError("SaveArrestCharged:" + ex.Message);
                return 0;

            }
        }


        private static int SaveDisposition(CData d, DataRow descriptorTable, int pid
           , DataRow charge, string SID, string identity)
        {
            try
            {
                //DispositionCharge Data


                string poa = Convert.ToString(descriptorTable["poa"]);

                int CourtLocation = getCountyID(poa, d);
                LogEvent("Using County ID:" + Convert.ToString(CourtLocation));



                int iDispositionNumber = d.getMaxID(Convert.ToString(pid), "DSPNumber");
                //now increment the Disposition;

                string PalmPrintsTakenFlag = Convert.ToString(descriptorTable["palmPrintsAvailable"]);

                int PIDNumber = pid;
                int DSPNumber = iDispositionNumber;
                //string ArrestNumber = Convert.ToString(descriptorTable[""]); ok to be null
                //string CourtCaseNumber = Convert.ToString(descriptorTable[""]); ok to be null
                int CourtLoc = CourtLocation;
                DateTime DispDate = DateTime.Now;
                string ConfinementType = "P"; //per Robert Rogers 02/10/2006
                string ConfinementTerm = Convert.ToString(charge["disposition"]);
                string CommitFPCReceivedFlag = "Y";
                string CommitPhotoSubmittedFlag = Convert.ToString(descriptorTable["photoAvailable"]);
                string CommitFPCToFBIFlag = "Y";
                //string ProbationTime = Convert.ToString(descriptorTable[""]);
                //string ProbationCondition = Convert.ToString(descriptorTable[""]);
                string PrisonORI = Convert.ToString(descriptorTable["ori"]);
                string InmateNumber = SID;
                DateTime DateReceived = getDatefromAfisString(Convert.ToString(descriptorTable["dateArrested"]));
                //string DateDischarged = Convert.ToString(descriptorTable[""]);
                DateTime EnterDateTime = DateTime.Now;
                string EnterUserID = identity;
                DateTime UpdateDateTime = DateTime.Now;
                string UpdateUserID = identity;



                DataSet dsDisposition = new DataSet();
                string sqlDisposition = "Select * from Disposition";
                dsDisposition = d.GetEmptyDataSet(sqlDisposition, "Dispositions", dsDisposition, false);
                DataTable dtDisposition = dsDisposition.Tables["Dispositions"];
                DataRow dr = dtDisposition.NewRow();
                string DataList = "";
                foreach (DataColumn dc in dtDisposition.Columns)
                {
                    DataList += dc.ColumnName + " " + Convert.ToString(dc.MaxLength) + "\n";
                }

                Utilities.LogEvent(DataList);


                dr["PIDNumber"] = PIDNumber;
                dr["DSPNumber"] = DSPNumber;
                //dr["ArrestNumber"] = ArrestNumber;
                //dr["CourtCaseNumber"] = CourtCaseNumber;
                dr["CourtLoc"] = CourtLoc;
                dr["DispDate"] = DispDate;
                dr["ConfinementType"] = ConfinementType;
                dr["ConfinementTerm"] = ConfinementTerm;
                dr["CommitFPCReceivedFlag"] = CommitFPCReceivedFlag;
                dr["CommitPhotoSubmittedFlag"] = CommitPhotoSubmittedFlag;
                dr["CommitFPCToFBIFlag"] = CommitFPCToFBIFlag;
                //dr["ProbationTime"] = ProbationTime;
                //dr["ProbationCondition"] = ProbationCondition;
                dr["PrisonORI"] = PrisonORI;
                dr["InmateNumber"] = SID;
                dr["DateReceived"] = DateReceived;
                //dr["DateDischarged"] = DateDischarged;
                dr["EnterDateTime"] = EnterDateTime;
                dr["EnterUserID"] = EnterUserID;
                dr["UpdateDateTime"] = UpdateDateTime;
                dr["UpdateUserID"] = UpdateUserID;
                DataList = "";
                foreach (DataColumn dc in dtDisposition.Columns)
                {
                    DataList += dc.ColumnName + ":" + Convert.ToString(dr[dc.ColumnName]) + "\n";
                }
                Utilities.LogEvent("New Disposition:" + DataList);
                //add the row to the table;
                dtDisposition.Rows.Add(dr);
                //save to the database
                d.SaveDataTable(sqlDisposition, "Dispositions", dsDisposition, false);
                return iDispositionNumber;
            }
            catch (Exception ex)
            {
                Utilities.LogError("SaveDispositionCharged:" + ex.Message);
                return 0;

            }
        }



        private static void SaveDispositionFromAOC(CData d, DataSet ds, DataSet dsCCH, string identity, string SID)
        {
            try
            {
                //DispositionCharge Data

                DataTable dtCCHOffender = dsCCH.Tables["Offender"];
                DataTable dtOffense = dsCCH.Tables["Offense"];
                DataRow drOffender = dtCCHOffender.Rows[0];

                string citation = Convert.ToString(dtOffense.Rows[0]["Citation"]);
                string ArrestNumber = Convert.ToString(dtOffense.Rows[0]["ArrestNumber"]);
                DataTable dtCharge = ds.Tables["charge"];
                DataTable dtCase = ds.Tables["case"];
                DataRow drCase = dtCase.Rows[0];
                //find the poa
                string poa = Convert.ToString(drCase["cas_county_num"]);
                int CourtLocation = Convert.ToInt32(poa);
                string CourtCaseNumber = Convert.ToString(drCase["cas_num"]);
                int mpi = Convert.ToInt32(drOffender["MPINumber"]);
                int pid = Convert.ToInt32(drOffender["PIDNumber"]);

                DataRow drCharge = dtCharge.Rows[0];


                try
                {

                    string violCode = Convert.ToString(drCharge["chg_uor_code"]);
                    if (violCode.Length == 7)
                        violCode = violCode.Substring(1, 5);
                    DateTime dispositionDate = Convert.ToDateTime(drCharge["chg_disp_date"]);
                    DataRow drOffense = getAOCMatchOffenseRow(drCharge, dtOffense);

                    DataSet dsDisposition = new DataSet();



                    //LogEvent("Using County ID:" + Convert.ToString(CourtLocation));

                    //we have to lookup this disposition and see if it exists first before we insert it
                    string sqlDispoLookup = "Select a.DSPNumber from Disposition a " +
                                            " Where a.PIDNumber  = " + pid + " and a.ArrestNumber = " + ArrestNumber;

                    dsCCH = d.PopulateDataSet(sqlDispoLookup, "TempDispo", dsCCH);
                    DataTable dtDispoLookup = dsCCH.Tables["TempDispo"];

                    int iDispositionNumber;

                    if (dtDispoLookup.Rows.Count > 0)
                    {
                        iDispositionNumber = Convert.ToInt32(dtDispoLookup.Rows[0][0]);
                    }
                    else
                    {
                        iDispositionNumber = d.getMaxID(Convert.ToString(pid), "DSPNumber");
                    }
                    //now increment the Disposition;

                    //string PalmPrintsTakenFlag = Convert.ToString(descriptorTable["palmPrintsAvailable"]);

                    int PIDNumber = pid;
                    int DSPNumber = iDispositionNumber;
                    //string ArrestNumber = Convert.ToString(descriptorTable[""]); ok to be null
                    //string CourtCaseNumber = CourtCaseNumber;
                    int CourtLoc = CourtLocation;
                    DateTime DispDate = Convert.ToDateTime(drCharge["chg_disp_date"]);
                    //string ConfinementType = "P"; //per Robert Rogers 02/10/2006
                    //string ConfinementTerm = Convert.ToString(charge["disposition"]);
                    string CommitFPCReceivedFlag = "N";
                    string CommitPhotoSubmittedFlag = "N";
                    string CommitFPCToFBIFlag = "N";
                    //string ProbationTime = Convert.ToString(descriptorTable[""]);
                    //string ProbationCondition = Convert.ToString(descriptorTable[""]);
                    //string PrisonORI = Convert.ToString(descriptorTable["ori"]);
                    //string InmateNumber = SID;
                    DateTime DateReceived = DateTime.Now;
                    //string DateDischarged = Convert.ToString(descriptorTable[""]);
                    DateTime EnterDateTime = DateTime.Now;
                    string EnterUserID = identity;
                    DateTime UpdateDateTime = DateTime.Now;
                    string UpdateUserID = identity;

                    string sqlDisposition = "Select * from Disposition where PIDNumber = '" + pid + "' and DSPNumber = '" + DSPNumber + "'";
                    dsDisposition = d.PopulateDataSet(sqlDisposition, "Dispositions", dsDisposition);
                    DataTable dtDisposition = dsDisposition.Tables["Dispositions"];
                    bool newRow = false;
                    DataRow dr;
                    if (dtDisposition.Rows.Count == 0)
                    {
                        dr = dtDisposition.NewRow();
                        newRow = true;
                    }
                    else
                    {
                        dr = dtDisposition.Rows[0];

                    }

                    string DataList = "";
                    foreach (DataColumn dc in dtDisposition.Columns)
                    {
                        DataList += dc.ColumnName + " " + Convert.ToString(dc.MaxLength) + "\n";
                    }

                    Utilities.LogEvent(DataList);


                    dr["PIDNumber"] = PIDNumber;
                    dr["DSPNumber"] = DSPNumber;
                    dr["ArrestNumber"] = ArrestNumber;
                    dr["CourtCaseNumber"] = CourtCaseNumber;
                    dr["CourtLoc"] = CourtLoc;
                    dr["DispDate"] = DispDate;
                    //dr["ConfinementType"] = ConfinementType; //not available fdrom AOC
                    //dr["ConfinementTerm"] = ConfinementTerm; //not available fdrom AOC
                    dr["CommitFPCReceivedFlag"] = CommitFPCReceivedFlag;
                    dr["CommitPhotoSubmittedFlag"] = CommitPhotoSubmittedFlag; //not available fdrom AOC defaulted to N
                    dr["CommitFPCToFBIFlag"] = CommitFPCToFBIFlag;
                    //dr["ProbationTime"] = ProbationTime;
                    //dr["ProbationCondition"] = ProbationCondition;
                    //dr["PrisonORI"] = PrisonORI;
                    //dr["InmateNumber"] = SID;
                    //dr["DateReceived"] = DateReceived; should be null as we do not have this information available
                    //dr["DateDischarged"] = DateDischarged;
                    if (newRow)
                    {
                        dr["EnterDateTime"] = EnterDateTime;

                        dr["EnterUserID"] = EnterUserID;
                    }
                    dr["UpdateDateTime"] = UpdateDateTime;
                    dr["UpdateUserID"] = UpdateUserID;
                    DataList = "";
                    foreach (DataColumn dc in dtDisposition.Columns)
                    {
                        DataList += dc.ColumnName + ":" + Convert.ToString(dr[dc.ColumnName]) + "\n";
                    }
                    Utilities.LogEvent("New Disposition:" + DataList);
                    //add the row to the table;
                    if (newRow)
                    {
                        dtDisposition.Rows.Add(dr);
                    }
                    //save to the database
                    d.SaveDataTable(sqlDisposition, "Dispositions", dsDisposition, false);
                    //do the final violation here
                    string tempError = "";
                    SaveFinalViolationFromAOC(ds, dsCCH, d, pid, DSPNumber, SID, out tempError, identity);


                }
                catch (Exception ex3)
                {
                    LogEvent("Fail inside SaveDispo for AOC " + ex3.Message);
                }



            }
            catch (Exception ex)
            {
                Utilities.LogError("SaveDispositionCharged:" + ex.Message);



            }
        }


        public static DataRow getAOCMatchOffenseRow(DataRow drCharge, DataTable dtOffense)
        {
            string viol = Convert.ToString(drCharge["chg_uor_code"]);
            try
            {
                foreach (DataRow dr in dtOffense.Rows)
                {

                    string cchViol = Convert.ToString(dr["ViolCode"]);
                    if (cchViol == viol)
                        return dr;
                }
            }
            catch (Exception ex)
            {
                LogError("Error locating Offense Record to match" + ex.Message);
                return null;

            }
            return null;

        }


        public static void GetAgencyInfo(string ori, out string Name, out string Location, CData d)
        {

            try
            {
                string sql = "Select * from Agency where ORI = '" + ori + "'";
                SqlDataReader dr = d.GetDataReader(sql);
                if (dr.HasRows)
                {
                    dr.Read();
                    Name = Convert.ToString(dr[2]);
                    Location = Convert.ToString(dr[7]) + ", " + Convert.ToString(dr[9]);

                }
                else
                {

                    Name = "UNKNOWN";
                    Location = "UNKNOWN";
                    Utilities.LogError("UNKNOWN ORI RECEIVED for new Arrest: " + ori);

                }
                dr.Close();
            }
            catch (Exception ex)
            {
                Name = "UNKNOWN";
                Location = "UNKNOWN";
                Utilities.LogError(ex.Message);

            }




        }


        private static void saveAddressInfo(DataSet ds, CData d, int pid, string identity)
        {
            try
            {
                DataTable dtAddress = ds.Tables["address"];

                for (int i = dtAddress.Rows.Count - 1; i >= 0; i--)
                {
                    DataRow drAddress = dtAddress.Rows[i];
                    //update address  
                    Utilities.LogEvent("About to run save address Count " + Convert.ToString(i));
                    SaveAddress(drAddress, pid, d, identity);
                }
            }
            catch (Exception ex)
            {
                LogError("Address Save Error  " + ex.Message);
            }
        }



        private static void saveSMT(DataSet ds, CData d, int mpi)
        {
            try
            {
                if (ds.Tables.Contains("smt"))
                {

                    DataTable dt = ds.Tables["smt"];
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        string TypeLookup = Convert.ToString(dt.Rows[i]["smtType"]);

                        string SMT = Convert.ToString(dt.Rows[i]["smtCode"]);
                        string COM = Convert.ToString(dt.Rows[i]["smtDescription"]);



                        int SMTType = getSMTDescID(TypeLookup, d);
                        LogEvent("SMTType is " + Convert.ToString(SMTType));

                        string strType = Convert.ToString(SMTType);
                        if (SMT.Length > 0)
                            SaveNameProperty("NameSMT", "SMT", trimString(SMT, 10), "SMTDescCode", strType, "COM", trimString(COM, 800), mpi, d, true);
                    }


                }
            }
            catch { }

        }

        private static void saveNamePropertyInfo(DataSet ds, CData d, DataRow descriptorTable, int mpi)
        {
            //now save the following items
            //SOC
            string SOC = Convert.ToString(descriptorTable["ssn"]);
            //9 Length
            if (SOC.Length > 0)
                SaveNameProperty("SOC", trimString(SOC, 9), mpi, d, true);
            //POB 2 Length
            string POB = Convert.ToString(descriptorTable["pob"]);

            if (POB.Length > 0)
                SaveNameProperty("POB", trimString(POB, 2), mpi, d, true);
            //DOB
            string DOB = Convert.ToString(descriptorTable["dob"]);
            if (DOB.Length > 0)
                SaveNameProperty("DOB", DOB, mpi, d, true);




            //SEX Length 1
            string SEX = Convert.ToString(descriptorTable["sex"]);

            if (SEX.Length > 0)
                SaveNameProperty("SEX", trimString(SEX, 2), mpi, d, true);
            //RAC Length 1            
            string RAC = Convert.ToString(descriptorTable["race"]);
            //substring handles the issue of Unknown coming across. CCH only understands U
            if (RAC.Length > 0)
                SaveNameProperty("RAC", trimString(RAC, 1), mpi, d, true);

            //OLN Operator License. No way to know if the license is from which state so leaving as KY
            //Length 25
            string OLN = Convert.ToString(descriptorTable["license"]);
            if (OLN.Length > 0)
                SaveNameProperty("NameOperatorLicense", "OLN", trimString(OLN, 25), "OLS", "KY", mpi, d, true);

            //Save Alias  Information





            //MNU comes from a different table in the xml
            DataTable dtMNU = ds.Tables["miscNoRec"];
            int mnuCount = 0;
            foreach (DataRow drMNU in dtMNU.Rows)
            {
                //length 2
                string MNUTYPE = Convert.ToString(drMNU[0]);
                //length 18
                string MNU = Convert.ToString(drMNU[1]);
                bool tempUpdate = false;
                if (mnuCount == 0)
                    tempUpdate = true;
                mnuCount++;
                LogEvent("Inside MNU");
                if (MNUTYPE.Length > 0)
                    SaveNameProperty("NameMNU", "MNUType", trimString(MNUTYPE, 2), "MNU", trimString(MNU, 18), mpi, d, tempUpdate);

            }
        }

        private static void savePeopleIndex(CData d, DataRow descriptorTable, int mpi)
        {

            try
            {


                DataSet ds = new DataSet();
                //string sql = "Select * from PeoplIndex where MPINumber = " + Convert.ToString(mpi);




                //   height	PeopleIndex	HGT
                string HGT = Convert.ToString(descriptorTable["height"]);

                // REPLACE ' CHAR
                HGT = HGT.Replace("'", "");
                //   weight	PeopleIndex	WGT
                string WGT = Convert.ToString(descriptorTable["weight"]);

                //   eyeColor	PeopleIndex	EYE
                string EYE = Convert.ToString(descriptorTable["eyeColor"]);
                //   hairColor	PeopleIndex	HAI
                string HAI = Convert.ToString(descriptorTable["hairColor"]);



                //SKN Tone
                string SKN = Convert.ToString(descriptorTable["skinTone"]);


                string sql = "Select MPINUmber ";

                if (HAI.Length == 3)
                    sql += ",HAI";


                if (WGT.Length == 3)
                    sql += ",WGT";

                if (HGT.Length == 3)
                    sql += ",HGT";

                if (EYE.Length == 3)
                    sql += ",EYE";

                if (SKN.Length == 3)
                    sql += ",SKN";


                sql += ", SystemOwner from PeopleIndex where MPINumber = " + Convert.ToString(mpi);
                LogEvent(sql + " for PeopleIndex");
                if (HAI == "BAL")
                    HAI = "BLD";

                ds = d.PopulateDataSet(sql, "PeopleIndex", ds);


                DataTable dt = ds.Tables["PeopleIndex"];
                DataRow dr;
                bool newRow = false;
                if (dt.Rows.Count == 0)
                {
                    newRow = true;
                    dr = dt.NewRow();
                }
                else
                {
                    dr = dt.Rows[0];
                }


                dr["MPINumber"] = mpi;
                dr["SystemOwner"] = 'C';


                if (HAI.Length == 3)
                    dr["HAI"] = HAI;


                if (WGT.Length == 3)
                    dr["WGT"] = WGT;

                if (HGT.Length == 3)
                    dr["HGT"] = HGT;

                if (EYE.Length == 3)
                    dr["EYE"] = EYE;

                if (SKN.Length == 3)
                    dr["SKN"] = SKN;



                if (newRow)
                    dt.Rows.Add(dr);

                d.SaveDataTable(sql, "PeopleIndex", ds, false);
            }
            catch (Exception ex)
            {

                LogError("PeopleIndex Error:" + ex.Message);

            }

        }




        private static string saveNameIndex(CData d, DataRow descriptorTable, int mpi)
        {

            string lastName = "lastName";
            string firstName = "firstName";
            string middleName = "middleName";
            string suffixName = "suffixName";

            if (descriptorTable.Table.Columns.Contains("aliasLast"))
            {
                lastName = "aliasLast";
                firstName = "aliasFirst";
                middleName = "aliasMiddle";
                suffixName = "aliasSuffix";
            }


            //lastName		LastName
            string LastName = Convert.ToString(descriptorTable[lastName]);
            //firstName	FirstName
            string FirstName = Convert.ToString(descriptorTable[firstName]);
            //middleName MiddleName            

            string MNINumber = "";

            string MiddleName = Convert.ToString(descriptorTable[middleName]).Replace("-", "");
            //suffixName OtherName
            string OtherName = Convert.ToString(descriptorTable[suffixName]).Replace("-", "");

            int totalLength = LastName.Length + FirstName.Length + MiddleName.Length + OtherName.Length;

            while (totalLength > 30)
            {


                if (LastName.Length > 13)
                    LastName = LastName.Substring(0, 10);

                if (FirstName.Length > 13)
                    FirstName = FirstName.Substring(0, 10);

                if (MiddleName.Length > 2)
                    MiddleName = MiddleName.Substring(0, 2);


                if (OtherName.Length > 2)
                    OtherName = OtherName.Substring(0, 2);

            }

            // we are just going to insert this because we do not have a requirement to create a soundex
            string sql = "Select MNINumber from NameIndex where LastName = '" + LastName.Replace("'", "''") + "'" +
                    " and FirstName = '" + FirstName.Replace("'", "''") + "'" +
                    " and MiddleName = '" + MiddleName.Replace("'", "''") + "'" +
                    " and OtherName = '" + OtherName.Replace("'", "''") + "'" +
                    " and MPINumber = " + Convert.ToString(mpi);
            SqlDataReader drName = d.GetDataReader(sql);
            LogEvent("Middle Name is" + MiddleName);

            bool nameFound = false;
            if (drName.HasRows)
            {
                drName.Read();
                int MNI = Convert.ToInt32(drName[0]);
                MNINumber = Convert.ToString(MNI);

                nameFound = true;

            }
            drName.Close();
            // now see if there are any records for this mpi number
            if (!nameFound)
            {
                sql = "Select MNINumber from NameIndex where MPINumber = " + Convert.ToString(mpi);
                drName = d.GetDataReader(sql);

                string NameTypeCode = "B";
                if (drName.HasRows)
                {
                    NameTypeCode = "A";
                    drName.Read();

                }
                drName.Close();


                int NameID = d.getMaxID("NameIndex", "MNINumber");
                MNINumber = Convert.ToString(NameID);


                //all records are primary to show up in the CCH application

                string primaryVal = "Y";

                string last_name_ndx = StringFunctions.GetSoundex(LastName, false, false);

                if (last_name_ndx.Length > 6)
                    last_name_ndx = last_name_ndx.Substring(0, 6);

                //string first_name_ndx = SOUNDEX.genLastSoundex(first_name).Substring(0,4);

                string first_name_ndx = StringFunctions.GetSoundex(FirstName, true, false);
                if (first_name_ndx.Length > 4)
                    first_name_ndx = first_name_ndx.Substring(0, 4);


                string first_name_ndx_nick = StringFunctions.GetSoundex(FirstName, true, true);
                if (first_name_ndx_nick.Length > 4)
                    first_name_ndx_nick = first_name_ndx_nick.Substring(0, 4);


                string middle_name_ndx = StringFunctions.GetSoundex(MiddleName, true, false);
                if (middle_name_ndx.Length > 4)
                    middle_name_ndx = middle_name_ndx.Substring(0, 4);




                //now we have to lookup the soundexnumber
                string lastgroupnum = getGroupNum(last_name_ndx, "Last", d);
                string firstgroupnum = getGroupNum(first_name_ndx_nick, "First", d);

                sql = "Insert into NameIndex (LastName, FirstName, MiddleName,OtherName,MPINumber,MNINumber,NameTypeCode,LastNameCode, FirstNameCode,MiddleNameCode,RealNameFlag, SystemOwner,LastNameGroupNum,FirstNameGroupNum) values ('" +
                        LastName.Replace("'", "''") + "','" + FirstName.Replace("'", "''") + "','" + MiddleName.Replace("'", "''") + "','" + OtherName.Replace("'", "''") + "'," + mpi + "," + NameID + ",'" + NameTypeCode + "','" + last_name_ndx.Replace("'", "''") + "','" + first_name_ndx.Replace("'", "''") + "','" + middle_name_ndx.Replace("'", "''") + "','" + primaryVal + "','C'," + lastgroupnum + "," + firstgroupnum + ")";
                d.RunSQL(sql);
            }


            return MNINumber;
        }





        private static int getOfficerNameIndex(CData d, string Officer)
        {



            try
            {

                string[] tokens = Officer.Split(' ');

                int MPINumber = 0;


                //lastName		LastName
                string LastName = tokens[tokens.Length - 1];
                //firstName	FirstName
                string FirstName = "OFC";
                //middleName MiddleName            




                if (LastName.Length > 10)
                    LastName = LastName.Substring(0, 10);

                if (FirstName.Length > 10)
                    FirstName = FirstName.Substring(0, 10);






                // we are just going to insert this because we do not have a requirement to create a soundex
                string sql = "Select MPINumber from NameIndex where LastName = '" + LastName.Replace("'", "''") + "'" +
                        " and NameTypeCode = 'O'";
                SqlDataReader drName = d.GetDataReader(sql);

                bool nameFound = false;
                if (drName.HasRows)
                {
                    drName.Read();
                    MPINumber = Convert.ToInt32(drName[0]);
                    nameFound = true;

                }
                drName.Close();
                // now see if there are any records for this mpi number
                if (!nameFound)
                {



                    int NameID = d.getMaxID("NameIndex", "MNINumber");
                    string MNINumber = Convert.ToString(NameID);

                    MPINumber = d.getMaxID("NameIndex", "MPINumber");
                    string sMPINumber = Convert.ToString(MPINumber);

                    SavePeopleIndex("PeopleIndex", "HGT", "000",
                    "WGT", "000", "EYE", "000", "HAI", "000", "SKN", "000", MPINumber, d);
                    //all records are primary to show up in the CCH application

                    string primaryVal = "Y";
                    string MiddleName = "";
                    string OtherName = "";

                    string last_name_ndx = StringFunctions.GetSoundex(LastName, false, false);

                    if (last_name_ndx.Length > 6)
                        last_name_ndx = last_name_ndx.Substring(0, 6);

                    //string first_name_ndx = SOUNDEX.genLastSoundex(first_name).Substring(0,4);

                    string first_name_ndx = StringFunctions.GetSoundex(FirstName, true, false);
                    if (first_name_ndx.Length > 4)
                        first_name_ndx = first_name_ndx.Substring(0, 4);




                    string NameTypeCode = "O";


                    //now we have to lookup the soundexnumber
                    string lastgroupnum = getGroupNum(last_name_ndx, "Last", d);
                    string firstgroupnum = getGroupNum(first_name_ndx, "First", d);

                    sql = "Insert into NameIndex (LastName, FirstName, MiddleName,OtherName,MPINumber,MNINumber,NameTypeCode,LastNameCode, FirstNameCode,RealNameFlag, SystemOwner,LastNameGroupNum,FirstNameGroupNum) values ('" +
                                LastName.Replace("'", "''") + "','" + FirstName.Replace("'", "''") + "','" + MiddleName.Replace("'", "''") + "','" + OtherName.Replace("'", "''") + "'," + sMPINumber + "," + MNINumber + ",'" + NameTypeCode + "','" + last_name_ndx.Replace("'", "''") + "','" + first_name_ndx.Replace("'", "''") + "','" + primaryVal + "','C'," + lastgroupnum + "," + firstgroupnum + ")";
                    d.RunSQL(sql);
                }


                return MPINumber;
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                return 0;


            }
        }




        public static string getGroupNum(string name_ndx, string ndex_type, CData d)
        {
            //special cases

            if (name_ndx.Substring(0, 1) == "X" && ndex_type == "Last")
                return "506";


            if (ndex_type == "Middle")
                ndex_type = "First";

            name_ndx = name_ndx.Replace("-", " ");
            /*
                        if (ndex_type == "Last")
                        {
                            if (name_ndx.IndexOf("CANG-") == 0)
                                return "82";

                            if (name_ndx.IndexOf("MALAR-") == 0)
                                return "284";

                            if (name_ndx.IndexOf("BACAR-") == 0)
                                return "18";

                            if (name_ndx.IndexOf("MAR-PA") == 0)
                                return "292";

                            if (name_ndx.IndexOf("BANAT-") == 0)
                                return "29";
                            if (name_ndx.IndexOf("CAX-BR") == 0)
                                return "103";

                
                        }
                        int findHyphen = name_ndx.IndexOf("-");
                        if(findHyphen > 0)
                            name_ndx = name_ndx.Substring(0,findHyphen);

             */
            string GroupNum = "1";
            try
            {

                //get the first char and pull a list in group number order                

                string sql = "Select * from " + ndex_type + "NameSoundex where Name like '" + name_ndx.Substring(0, 1) + "%' order by GroupNum";
                SqlDataReader dr = d.GetDataReader(sql);

                while (dr.Read())
                {


                    string nam = Convert.ToString(dr[1]);
                    nam = nam.Replace("~", "Z");
                    nam = nam.Replace("-", "");
                    //GroupNum = Convert.ToString(dr[0]);


                    int compareMatch = name_ndx.CompareTo(nam);
                    //LogEvent(name_ndx + " " + nam  + " match is " + Convert.ToString(compareMatch));                          


                    //if(compareMatch <= 0 && name_ndx.Length <= nam.Length)
                    if (compareMatch <= 0)
                    {
                        GroupNum = Convert.ToString(dr[0]);
                        break;
                    }


                }
                dr.Close();




            }
            catch (Exception ex)
            {


                LogError(ex.Message);


            }

            //LogEvent(GroupNum + " is GroupNum");
            return GroupNum;




        }



        public static bool SaveNameProperty(string propertyName, string value, int MPINumber, CData d, bool updateOthers)
        {
            string sql = "";
            try
            {
                //if update other flag is there set others to not primary before beginning
                string table = "Name" + propertyName;


                //if (updateOthers)
                //{
                //    sql = "Update " + table + " set PrimaryValueFlag = 'N'  where MPINumber = " + MPINumber;
                //    d.RunSQL(sql);
                //}


                sql = "Select count(*) as counta from " + table + " where MPINumber = " + MPINumber;
                SqlDataReader dr = d.GetDataReader(sql);
                int count = 0;
                string primaryValueFlag = "N";
                if (dr.HasRows)
                {
                    dr.Read();
                    count = Convert.ToInt32(dr[0]);

                    //check to see if record exists if not primary value flag is Y otherwise its N
                    if (count == 0)
                        primaryValueFlag = "Y";

                }
                dr.Close();
                //insert the record

                sql = "Insert into " + table + " values (" + MPINumber + ",'" + value.Replace("'", "''") + "','" + primaryValueFlag + "')";

                d.RawRunSQL(sql);

                return true;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message + " sql:" + sql);
                Utilities.LogError(ex.StackTrace);
                return false;
            }


        }

        public static bool SaveNameProperty(string table, string propertyName, string value, string propertyName2, string value2, int MPINumber, CData d, bool updateOthers)
        {
            string sql = "";
            try
            {
                sql = "Select count(*) as counta from " + table + " where MPINumber = " + MPINumber;
                SqlDataReader dr = d.GetDataReader(sql);
                int count = 0;
                string primaryValueFlag = "N";
                if (dr.HasRows)
                {
                    dr.Read();
                    count = Convert.ToInt32(dr[0]);

                    //check to see if record exists if not primary value flag is Y otherwise its N
                    if (count == 0)
                        primaryValueFlag = "Y";

                }
                dr.Close();
                //insert the record

                sql = "Insert into " + table + "(MPINumber, " + propertyName + "," + propertyName2 + ",PrimaryValueFlag) values (" + MPINumber + ",'" + value.Replace("'", "''") + "','" + value2.Replace("'", "''") + "','" + primaryValueFlag + "')";
                d.RawRunSQL(sql);

                return true;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message + " sql:" + sql);

                Utilities.LogError(ex.StackTrace);
                return false;
            }


        }


        public static bool SaveNameProperty(string table, string propertyName, string value, string propertyName2,
            string value2, string propertyName3, string value3, int MPINumber, CData d, bool updateOthers)
        {
            string sql = "";
            try
            {


                sql = "Select count(*) as counta from " + table + " where MPINumber = " + MPINumber;
                SqlDataReader dr = d.GetDataReader(sql);
                int count = 0;
                string primaryValueFlag = "N";
                if (dr.HasRows)
                {
                    dr.Read();
                    count = Convert.ToInt32(dr[0]);

                    //check to see if record exists if not primary value flag is Y otherwise its N
                    if (count == 0)
                        primaryValueFlag = "Y";

                }
                dr.Close();

                //insert the record

                sql = "Insert into " + table + " values (" + MPINumber + ",'" + value.Replace("'", "''") + "','" + value2.Replace("'", "''") + "','" + value3.Replace("'", "''") + "','" + primaryValueFlag + "')";
                d.RawRunSQL(sql);

                return true;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message + " sql:" + sql);

                Utilities.LogError(ex.StackTrace);
                return false;
            }


        }



        //this is typically used with PeopleIndex
        public static bool SavePeopleIndex(string table, string propertyName, string value,
                                string propertyName2, string value2,
                                string propertyName3, string value3,
                                string propertyName4, string value4, string propertyName5, string value5, int MPINumber, CData d)
        {
            string sql = "";
            try
            {





                sql = "Update " + table + " set " + propertyName + "='" + value.Replace("'", "''") + "',"
                                + propertyName2 + "='" + value2.Replace("'", "''") + "',"
                                + propertyName3 + "='" + value3.Replace("'", "''") + "',"
                                + propertyName4 + "='" + value4.Replace("'", "''") + "',"
                                + propertyName5 + "='" + value5.Replace("'", "''") + "',"
                                + " SystemOwner = 'C'  where MPINumber = " +
                                MPINumber;
                Utilities.LogEvent("Running SQL:" + sql);
                int numRecords = d.RunSQL(sql, true);
                //if no records were affected then this doesn't exist so do an insert
                if (numRecords < 1)
                {
                    sql = "Insert into " + table + "(MPINumber,HGT,WGT,EYE,HAI,SystemOwner) values (" + MPINumber + ",'" + value.Replace("'", "''") + "','"
                                                                + value2.Replace("'", "''") + "','"
                                                                + value3.Replace("'", "''") + "','"
                                                                + value4.Replace("'", "''") + "','C')";
                    d.RunSQL(sql);
                }
                return true;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message + " sql:" + sql);
                Utilities.LogError(ex.StackTrace);
                return false;
            }


        }

        public static bool SaveAddress(DataRow drAddress, int PIDNumber, CData d, string identity)
        {
            string sql = "";
            try
            {
                Utilities.LogEvent("Inside Save Address");
                //Get a Recordset of the addresses
                DataSet ds = new DataSet();
                sql = "Select * from Address where pidnumber = " + Convert.ToString(PIDNumber);
                ds = d.PopulateDataSet(sql, "Address", ds);
                //loop through the RECORD
                //if there is an exact match
                //bump that record to number one and adjust the others to fit
                DataTable dt = ds.Tables["address"];
                //length 7
                string StreetNumber = trimString(Convert.ToString(drAddress["resStreetnum"]), 7);
                //length 25
                string StreetName = trimString(Convert.ToString(drAddress["resStreetname"]), 25);
                //length 15
                string AptNo = trimString(Convert.ToString(drAddress["resAptNo"]), 15);
                //length 20
                string POBox = trimString(Convert.ToString(drAddress["resPOBox"]), 20);
                //length 20
                string CITY = trimString(Convert.ToString(drAddress["resCity"]), 20);
                //length 2
                string State = trimString(Convert.ToString(drAddress["resState"]), 2);
                //length 9
                string ZIP = trimString(Convert.ToString(drAddress["resZip"]), 9);
                int matchAdrNumber = 0;

                string[] address = new string[] { StreetNumber, StreetName, AptNo, POBox, CITY, State, ZIP };



                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    DataRow dr = dt.Rows[i];
                    bool recordMatch = false;
                    string StreetNumberTemp = Convert.ToString(dr["StreetNumber"]);
                    string StreetNameTemp = Convert.ToString(dr["StreetName"]);
                    string AptNoTemp = Convert.ToString(dr["AptNo"]);
                    string POBoxTemp = Convert.ToString(dr["POBox"]);
                    string CITYTemp = Convert.ToString(dr["CITY"]);
                    string StateTemp = Convert.ToString(dr["State"]);
                    string ZIPTemp = Convert.ToString(dr["ZIP"]);
                    string[] compare = new string[] { StreetNumberTemp, StreetNameTemp, AptNoTemp, POBoxTemp, CITYTemp, StateTemp, ZIPTemp };

                    for (int j = 0; j < compare.Length; j++)
                    {

                        if (compare[j] == address[j])
                        {
                            recordMatch = true;
                        }
                        else
                        {
                            recordMatch = false;
                            break;
                        }

                    }
                    //if we have a record match we have to set the matchid to the current i variable
                    if (recordMatch)
                    {
                        matchAdrNumber = Convert.ToInt32(dr[1]);
                        break;
                    }
                }

                //if it equals 0 we have a new address record which we will add at the end of the line
                if (matchAdrNumber == 0)
                {
                    int AddressLength = 0;
                    //make sure there is actually some data
                    for (int j = 0; j < address.Length; j++)
                    {
                        AddressLength += address[j].TrimEnd().Length;
                    }
                    int ADRNumber = d.getMaxID(Convert.ToString(PIDNumber), "ADRNumber");
                    if (AddressLength > 0)
                    {
                        sql = "Insert into Address (PIDNumber, ADRNumber,StreetNumber,StreetName, AptNo, POBox, CITY, State, ZIP,Archived,EnterDateTime,EnterUserID, CountryCode) values (" +
                                Convert.ToString(PIDNumber) + "," + Convert.ToString(ADRNumber) + ",'" + StreetNumber.Replace("'", "''") + "','" + StreetName.Replace("'", "''") + "','" + AptNo.Replace("'", "''") + "','" + POBox.Replace("'", "''") + "','" + CITY.Replace("'", "''") + "','" + State.Replace("'", "''") + "','" + ZIP.Replace("'", "''") + "','N',GETDATE(),'" + identity + "','US')";
                        d.RunSQL(sql);
                    }
                    else
                    {
                        LogEvent("Address too small omitting");

                    }


                }

                return true;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message + " sql:" + sql);
                Utilities.LogError(ex.StackTrace);
                return false;
            }


        }


        public static string GetFieldValue(DataRow dr, string fieldName)
        {
            string tReturn = "";
            try
            {

                if (dr.Table.Columns.Contains(fieldName))
                {
                    tReturn = Convert.ToString(dr[fieldName]);
                }
                else
                {
                    return "";
                }
            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);

            }
            return tReturn;

        }


        public static int GetFieldValueInt(DataRow dr, string fieldName)
        {
            int tReturn = 0;
            try
            {

                if (dr.Table.Columns.Contains(fieldName))
                {
                    tReturn = Convert.ToInt32(dr[fieldName]);
                }
                else
                {
                    return 0;
                }
            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message);

            }
            return tReturn;

        }


        public static string truncateDataField(string data, DataTable dt, int index)
        {
            try
            {
                string tReturn = "";
                if (data.Length > dt.Columns[index].MaxLength)
                {
                    tReturn = data.Substring(0, dt.Columns[index].MaxLength);
                    Utilities.LogEvent(data + " truncated to " + tReturn + " for Column " + dt.Columns[index].ColumnName);
                }
                else
                    tReturn = data;


                return tReturn;
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                return "";
            }

        }


        public static string truncateDataField(string data, DataTable dt, string index)
        {
            try
            {
                string tReturn = "";
                if (data.Length > dt.Columns[index].MaxLength)
                {
                    tReturn = data.Substring(0, dt.Columns[index].MaxLength);
                    Utilities.LogEvent(data + " truncated to " + tReturn + " for Column " + dt.Columns[index].ColumnName);
                }
                else
                    tReturn = data;


                return tReturn;
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                return "";
            }

        }





        public static DataSet SyncDataSet(DataSet source, DataSet dest)
        {
            //Utilities.LogEvent("Inside Sync");
            try
            {
                foreach (DataTable dt in source.Tables)
                {
                    //LogEvent("TABLE:" +  dt.TableName);
                    if (dest.Tables.Contains(dt.TableName))
                    {
                        //LogEvent(dt.TableName);
                        DataTable dtNew = dest.Tables[dt.TableName];
                        foreach (DataColumn dc in dt.Columns)
                        {
                            //LogEvent("COLUMN" + dc.ColumnName);
                            if (!dtNew.Columns.Contains(dc.ColumnName))
                            {
                                DataColumn dcNew = dtNew.Columns.Add();
                                dcNew.ColumnName = dc.ColumnName;

                                dcNew.SetOrdinal(dc.Ordinal);
                                dcNew.DataType = dc.DataType;
                            }

                        }

                    }
                    else
                    {
                        DataTable dtNew = dt.Clone();
                        dest.Tables.Add(dtNew);
                        LogEvent("TABLE:" + dt.TableName + " Added");
                    }
                }


            }
            catch (SqlException sqlex)
            {

                Utilities.LogError("DataSet Sync:" + sqlex.Source);
                Utilities.LogError("DataSet Sync:" + sqlex.Message);

            }
            catch (Exception ex)
            {

                Utilities.LogError("DataSet Sync:" + ex.Message);

            }
            return dest;




        }

        public static string trimString(string t, int length)
        {
            if (t.Length > length)
            {
                Utilities.LogEvent(t + " truncated to " + t.Substring(0, length));
                return t.Substring(0, length);
            }
            else
                return t;






        }



        public static void UpdateDatabases(string path, string switchDB, string TestDB)
        {
            LogEvent(path);
            string[] files = Directory.GetFiles(path, "UpdateTes*.sql");
            CData d = new CData(TestDB, true);
            for (int i = 0; i < files.Length; i++)
            {
                StreamReader sr = new StreamReader(files[i]);
                string sql = sr.ReadToEnd();
                sr.Close();
                LogEvent("Updating Test Database with \n" + sql);
                d.RunSQL(sql);
                DeleteFile(files[i]);
            }

            files = Directory.GetFiles(path, "UpdateSwit*.sql");
            d = new CData(switchDB, true);
            for (int i = 0; i < files.Length; i++)
            {
                StreamReader sr = new StreamReader(files[i]);
                string sql = sr.ReadToEnd();
                sr.Close();
                LogEvent("Updating Switch Database with \n" + sql);
                d.RunSQL(sql);
                DeleteFile(files[i]);
            }


        }


        /* Not Needed Fix has been executed
        public static void UpdateFixCCHNumber(string startDate, string CCHDB, string nType, string Table)
        {

            //get a list of PIDNumbers that have been inserted since the startdate
            //from the Table in question
            CData d = new CData(CCHDB,true);
            DataSet ds = new DataSet();
            string sql = "Select Distinct PIDNumber from " + Table + " Where EnterDateTime >= '" + startDate + "'";
            LogEvent(sql);
            ds = d.PopulateDataSet(sql, "PIDS", ds);
            //for each PID Look to see if the Max Matches CCHNumbers Table. If Not Run the Stored Procedure 
            //until it does by Calling d.getMaxID
            DataTable dt = ds.Tables["PIDS"];
            foreach (DataRow dr in dt.Rows)
            {
                int pid = Convert.ToInt32(dr[0]);
                sql = "Select MAX(" + nType + ") as MaxNum from " + Table + " where PIDNumber = " + Convert.ToString(pid);
                SqlDataReader drr = d.GetDataReader(sql);
                int maxRecordID = 0;
                if (drr.HasRows)
                {
                    drr.Read();
                    maxRecordID = Convert.ToInt32(drr[0]);

                }
                drr.Close();
                //get the numbers id
                sql = "Select " + nType + " from CCHNumbers where PIDNumber = " + Convert.ToString(pid);
                drr = d.GetDataReader(sql);
                int maxCCHNumbersID = 0;
                if (drr.HasRows)
                {
                    drr.Read();
                    maxCCHNumbersID = Convert.ToInt32(drr[0]);

                }

                drr.Close();

                while (maxRecordID > maxCCHNumbersID)
                {
                    
                    maxCCHNumbersID = d.getMaxID(Convert.ToString(pid), nType);
                    LogEvent("Updating PIDNumber" + Convert.ToString(pid) + " type:" + nType + " to " + maxCCHNumbersID);
                }




            }
        }
*/
        /* Not needed fix has been executed
        public static void UpdateFixOffense(string startDate, string CCHDB, string nType, string Table)
        {

            //get a list of PIDNumbers that have been inserted since the startdate
            //from the Table in question
            CData d = new CData(CCHDB, true);
            DataSet ds = new DataSet();
            string sql = "Select Distinct PIDNumber from " + Table + " Where EnterDateTime >= '" + startDate + "'";
            LogEvent(sql);
            ds = d.PopulateDataSet(sql, "PIDS", ds);
            //for each PID Look to see if the Max Matches CCHNumbers Table. If Not Run the Stored Procedure 
            //until it does by Calling d.getMaxID
            DataTable dt = ds.Tables["PIDS"];
            foreach (DataRow dr in dt.Rows)
            {
                int pid = Convert.ToInt32(dr[0]);
                sql = "Select * from Offense Where PIDNumber = " + Convert.ToString(pid) + " order By ArrestNumber, OffenseNumber ";
                LogEvent(sql);
                DataSet ds2 = new DataSet();
                d.PopulateDataSet(sql, "Offense", ds2);
                
                DataTable dt2 = ds2.Tables["Offense"];
                //clear everything out first // to avoid constraints
                int OffenseNumber = 0;
                foreach (DataRow dr2 in dt2.Rows)
                {
                    OffenseNumber++;
                    dr2["OffenseNumber"] = OffenseNumber + 10000;

                }
                d.SaveDataTable(sql, "Offense", ds2, false);

                OffenseNumber = 0;
                foreach (DataRow dr2 in dt2.Rows)
                {
                    OffenseNumber++;
                    dr2["OffenseNumber"] = OffenseNumber;

                }
                d.SaveDataTable(sql,"Offense",ds2,false);
                Utilities.LogEvent("Offense for PID:" + Convert.ToString(pid) + " Updated");
               
                //get the numbers id
                sql = "Select " + nType + " from CCHNumbers where PIDNumber = " + Convert.ToString(pid);
                SqlDataReader drr = d.GetDataReader(sql);
                int maxCCHNumbersID = 0;
                if (drr.HasRows)
                {
                    drr.Read();
                    maxCCHNumbersID = Convert.ToInt32(drr[0]);

                }

                drr.Close();

                while (OffenseNumber > maxCCHNumbersID)
                {
                    
                    maxCCHNumbersID = d.getMaxID(Convert.ToString(pid), nType);
                    LogEvent("Updating PIDNumber" + Convert.ToString(pid) + " type:" + nType + " to " + maxCCHNumbersID);
                }




            

            }
        }
                
            
        */





        //look up county id to store the integer in the database
        public static int getCountyID(string poa, CData d)
        {

            string sql = "Select * from CTCounty where UPPER(CTYName) = '" + poa.ToUpper() + "'";
            int iReturn = 0;
            SqlDataReader dr = d.GetDataReader(sql);
            try
            {

                if (dr.HasRows)
                {
                    dr.Read();
                    iReturn = Convert.ToInt32(dr[0]);
                    dr.Close();
                }
                else
                {
                    dr.Close();
                    sql = "Select * from CTCounty where UPPER(CTYName) = 'UNKNOWN'";
                    dr = d.GetDataReader(sql);
                    LogEvent("Unknown County : " + poa);
                    if (dr.HasRows)
                    {
                        dr.Read();
                        iReturn = Convert.ToInt32(dr[0]);
                        dr.Close();

                    }

                }

            }
            catch (Exception ex)
            {
                LogError(ex.Message);

                if (dr != null)
                    dr.Close();
                return 0;

            }
            return iReturn;


        }




        public static bool sendAOCArrests(string path, string url)
        {
            try
            {

                string[] files = Directory.GetFiles(path, "*.xml");
                LogEvent(Convert.ToString(files.Length) + " " + path);
                for (int i = 0; i < files.Length; i++)
                {

                    string dataFile = files[i];
                    //LogEvent(dataFile);
                    DataSet ds = new DataSet();

                    try
                    {
                        try
                        {
                            ds.ReadXml(dataFile);

                        }
                        catch (Exception ex2)
                        {
                            if (ex2.Message.IndexOf("The process cannot access the file") < 0)
                                LogError("aocMessageQueue error " + ex2.Message);
                            //wait 5 seconds then if it still errors out let the next error handler pause for 5 seconds.
                            Thread.Sleep(5000);
                            ds.ReadXml(dataFile);


                        }

                        if (IsValidCitation(ds))
                        {
                            if (!sendAOCArrest(ds, url))
                            {
                                ds.WriteXml(dataFile + ".cache");
                                return false;
                            }
                        }
                        else
                        {
                            AuditEvent("Possible Class D Not Sent to AOC", false);

                        }
                        File.Delete(dataFile);
                    }
                    catch (Exception innerEx)
                    {
                        AuditEvent("Unable to process Message Queued for later processing" + innerEx.Message, false);
                        if (!File.Exists(dataFile))
                            ds.WriteXml(dataFile);

                        return false;
                    }
                }

            }
            catch (Exception ex)
            {
                AuditEvent("Unable to process Message Queued" + ex.Message, false);
                return false;

            }

            return true;




        }


        public static bool IsValidCitation(DataSet ds)
        {
            try
            {
                //look to see if there is a citation number if no violation this is a class_d
                LogEvent("Inside IsValidCitation for AOC");
                LogDataSet(ds, "Arrest");
                int iLen = 0;
                try
                {
                    DataTable chargeTable = ds.Tables["charge"];
                    DataRow chargeKeyRow = chargeTable.Rows[0];
                    string citationNumber = Convert.ToString(chargeKeyRow["citationNo"]);
                    //if citation Number length < 7 its a class d and do not send it to AOC
                    iLen = citationNumber.Length;
                    if (citationNumber.Length == 7)
                    {
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    LogError(ex.Message + " " + Convert.ToString(iLen));
                    return false;
                }
                AuditEvent("Citation Length: " + Convert.ToString(iLen), false);
                return false;
            }
            catch (Exception final)
            {

                LogError(final.Message + " in IsValidCitation");
                return false;

            }
        }


        public static bool SaveAOCDisposition(DataSet ds, DataSet dsCCH, CData d, CData dSwitch, string identity, string SID)
        {

            SaveDispositionFromAOC(d, ds, dsCCH, identity, SID);
            return true;
        }

        public static bool sendAOCArrest(DataSet ds, string url)
        {
            StringWriter sw = new StringWriter();
            DateTime dStart = DateTime.Now;
            try
            {
                ds.WriteXml(sw);
                ds = PadCitationForAoc(ds);
                sw = new StringWriter();
                ds.WriteXml(sw);
                aoc_web_service.CCH c = new CCH();
                c.Url = url;

                c.Discover();
                c.Timeout = 60000;
                c.InsertArrest(ds);
                AuditEvent("AOC Connect Message Successfully sent " + sw.ToString(), true);
                return true;
            }
            catch (Exception ex)
            {
                DateTime dEnd = DateTime.Now;
                AuditEvent("AOC Connect Failed Message Queued Message Started at " + dStart.ToString() + " Ended at " + dEnd.ToString() + " " + ex.Message, false);
                AuditEvent(sw.ToString(), false);
                return false;
            }
        }

        private static DataSet PadCitationForAoc(DataSet ds)
        {

            //change the citation numbers to a valid citation for AOC
            string strArrestDate = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["dateArrested"]);
            DateTime chg_date = getDatefromAfisString(strArrestDate);

            //pad the front of the citation with the year of the offense
            // 2006 gets padded with 6
            string citPad = getCitationCheckPrefix(chg_date);
            DataTable dtCharge = ds.Tables["charge"];

            //get the first citation and then change them all

            DataRow drCharge = dtCharge.Rows[0];
            string citation = Convert.ToString(drCharge["citationNo"]);
            citation = citPad + citation;
            foreach (DataRow dr in dtCharge.Rows)
            {
                dr["citationNo"] = citation;


            }
            dtCharge.AcceptChanges();
            LogDataSet(ds, "Arrest For Aoc");
            return ds;
        }


        //look up scar mark tattoo description to store the integer in the database
        public static int getSMTDescID(string SMTType, CData d)
        {

            string sql = "Select * from CTSMTDescription where UPPER(SMTDescr) = '" + SMTType.ToUpper().Replace("'", "''") + "'";
            int iReturn = 0;
            LogEvent("SMT Query " + sql);
            SqlDataReader dr = d.GetDataReader(sql);
            try
            {

                if (dr.HasRows)
                {
                    dr.Read();
                    iReturn = Convert.ToInt32(dr[0]);

                }
                dr.Close();

            }
            catch (Exception ex)
            {
                LogEvent(ex.Message);

                if (dr != null)
                    dr.Close();
                return 0;

            }
            return iReturn;


        }

        private static void LogDataSet(DataSet ds, string name)
        {
            StringWriter sw = new StringWriter();
            ds.WriteXml(sw);
            LogEvent(name + ":" + sw.ToString());


        }

        public static string getCountyFromAfis(DataSet ds)
        {
            try
            {
                string County = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["poa"]);
                return County;

            }
            catch
            {
                return "KY0000000";
            }



        }


        public static string getOriFromAfis(DataSet ds)
        {
            try
            {
                string ORI = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["ori"]);
                return ORI;

            }
            catch
            {
                return "UNKNOWN";
            }



        }



        public static DateTime getDateArrestedFromAfis(DataSet ds)
        {
            try
            {
                string strDate = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["dateArrested"]);
                return getDatefromAfisString(strDate);

            }
            catch
            {
                return new DateTime(0);
            }



        }





        public static string getGenderFromAfis(DataSet ds)
        {
            try
            {
                string Gender = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["sex"]);
                return Gender;

            }
            catch
            {
                return "";
            }



        }

        public static string getRaceFromAfis(DataSet ds)
        {
            try
            {
                string Race = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["race"]);
                return Race;

            }
            catch
            {
                return "";
            }



        }

        public static DateTime getDOBFromAfis(DataSet ds)
        {
            try
            {




                string DOB = Convert.ToString(ds.Tables["descriptor-data"].Rows[0]["dob"]);
                DateTime dDOB = getDatefromAfisString(DOB);
                return dDOB;

            }
            catch
            {
                return new DateTime(1900,1,1);
            }



        }

        // Function to test for Positive Integers with zero inclusive

        public static bool IsWholeNumber(string strNumber)
        {
            Regex objNotWholePattern = new Regex("[^0-9]");

            return !objNotWholePattern.IsMatch(strNumber);
        }

        public static bool IsAlpha(string strToCheck)
        {
            Regex objAlphaPattern = new Regex("[^a-zA-Z]");

            return !objAlphaPattern.IsMatch(strToCheck);
        }


    }
}
