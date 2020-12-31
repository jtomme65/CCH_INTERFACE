using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Data;
using System.Xml.Linq;
using System.Threading;
using System.Configuration;
using Bcs.Integration.Services.BcsHost.Ky;
using CCH_AFIS.CommunicationPackages;

namespace CCH_AFIS
{
    public class CPIMessageQueue
    {
        private string _path = "";
        private string _database = "";
        private string _switchDatabase = "";
        private string _jmsDatabase = "";
        private string _mailto = "";
        private string _mailfrom = "";
        private string _tempStoragePath = "";
        private string _templateLocation;
        private string _smtpServer = "";
        private string _cch_identity = "";
        private CData _switchDatabaseConnection;

        public CData SwitchDatabaseConnection
        {
            get
            {
                return _switchDatabaseConnection;
            }
            set
            {
                _switchDatabaseConnection = value;
            }
        }

        private string _aoc_forward_storage = "";
        private string _aoc_url = "";

        public CPIMessageQueue(string path, string switchDatabase, string mailto,
            string mailfrom, string tempStoragePath, string templateLocation, string smtpServer, string cch_identity, string aoc_forward_storage, string aoc_url, string jmsDatabase)
        {
            _path = path;
            //   _database = database;
            _switchDatabase = switchDatabase;
            _switchDatabaseConnection = new CData(_switchDatabase,true);
            _mailfrom = mailfrom;
            _mailto = mailto;
            _tempStoragePath = tempStoragePath;
            _templateLocation = templateLocation;
            _smtpServer = smtpServer;
            _cch_identity = cch_identity;
            _jmsDatabase = jmsDatabase;
            _aoc_forward_storage = aoc_forward_storage;
            _aoc_url = aoc_url;
        }


        #region communication methods
        //public bool ProcessOutboundAfisMessage(XDocument outFile, string MessageType, string TCN)
        //{
        //    bool success = false;
        //    if (ConfigHelper.ProcessAfisEmailMessages)
        //    {
        //        MemoryStream memorystream = new MemoryStream(UTF32Encoding.Default.GetBytes(outFile.ToString()));

        //        Utilities.sendEmail(memorystream, _mailto, _mailfrom, MessageType, TCN, _smtpServer);
        //        success = true;
        //    }

        //    if (ConfigHelper.ProcessAfisQueueMessages)
        //    {
        //        //if email is active send email afis
        //        //m.
        //        IAFISComm descMessage = AFISQueueMessage.CreateAndSendAfisData(ConfigHelper.AfisOutboundQueuePath,
        //            MessageType, TCN, outFile);
        //        if (descMessage.Success)
        //        {

        //            success = true;

        //        }
        //        else
        //        {
        //            Utilities.LogError(descMessage.ErrorMessage);
        //            success = false;
        //        }

        //    }
        //    return false;
        //}

        #endregion


        public void runProcess()
        {
            try
            {
                DateTime startTime = DateTime.Now;
                while (true)
                {
                    System.Threading.Thread.Sleep(500);
                    long start = startTime.ToFileTimeUtc();
                    long now = DateTime.Now.ToFileTimeUtc();
                    long count = now - start;
                    TimeSpan timeChecker = new TimeSpan(count);
                    BcsHostKyClient client = new BcsHostKyClient();

                    client.ClientCredentials.UserName.UserName = ConfigHelper.kares_service_user;
                    client.ClientCredentials.UserName.Password = ConfigHelper.kares_service_password;

                    if (timeChecker.Minutes > 10)
                    {
                        Utilities.AuditEvent("Waiting for Returning CPI Transactions", true, _switchDatabase);
                        startTime = DateTime.Now;
                    }
                    
                    try
                    {
                        //get the directories files that are xml files
                        string[] files = Directory.GetFiles(_path, "*.xml");

                        //loop through all the files
                        for (int i = 0; i < files.Length; i++)
                        {
                            string file_path = files[i];
                            
                            XDocument xmlCPIInFile = null;
                            string xml = string.Empty;
                            string transType = string.Empty;
                            
                            try
                            {
                                //try to read the file if unble to read it get it next time
                                xml = File.ReadAllText(file_path);
                                Utilities.LogEvent("Inbound Message:" + xml);
                                xmlCPIInFile = XDocument.Parse(xml);
                                Utilities.LogEvent("Inbound Message Parsed:" + xmlCPIInFile.ToString());




                                if (xml.ToLower().Contains("<dispositions>"))
                                {
                                    transType = "disposition";
                                }
                                else
                                {
                                    transType = xmlCPIInFile.Descendants("type-of-trans").Single().Value;
                                }
                                Utilities.LogEvent("type-of-trans:" + transType);
                                try
                                {
                                    Utilities.AddAfisWorkflowTransaction(xml, _switchDatabase, true, "CPI");
                                }
                                catch
                                {
                                }
                            }
                            catch (Exception ex)
                            {
                                //if xml is empty then it means we could not access file
                                if (xml.Length > 0)
                                {
                                    Utilities.LogError("Invalid XML Message: \n " + xml);
                                    
                                    if (ex.Message.Contains("Unexpected end of file has occurred"))
                                    {
                                        //leave the file in place.  Perhaps its just not finished writing yet.
                                        Utilities.LogError(ex.Message + ": Waiting for file to complete");
                                    }
                                    else
                                    {
                                        Utilities.LogError(ex.Message);
                                        Utilities.DeleteFile(file_path);
                                    }
                                }
                                else
                                {
                                    Utilities.LogEvent("Unable to access " + file_path + " waiting for next pass");
                                }
                                continue;
                            }
                         
                            //open the file read its contents
                            //if its an SRE then send it to the SRE Process
                            //to do during process of ADDR read the file and determine which it is
                            // for now we just send it to SRE
                            Utilities.LogEvent("Trans Type is " + transType);
                            bool MessageFound = false;
                            if (transType.ToLower() == "srcs")
                            {
                                try
                                {
                                    Utilities.AuditEvent("Query Message Processing...\n" + xmlCPIInFile.ToString(), true, _switchDatabase);
                                    MessageFound = true;
                                    //write the file as is exactly to CPIOUtputQueue
                                    //File.Copy(
                                    Utilities.LogEvent("Before SidCleanse" + xmlCPIInFile.ToString());
                                    var sidlist = xmlCPIInFile.Descendants("sid");
                                    foreach (var x in sidlist)
                                    {
                                        string sid = (string)x.Value;
                                        if (sid.StartsWith("A"))
                                        {
                                            sid = "KY" + sid;
                                        }
                                        else if (!sid.StartsWith("KY") && sid.Length == 8)
                                        {
                                            sid = sid.Substring(2);
                                        }

                                        x.Value = sid;
                                    }
                                    Utilities.LogEvent("After SidCleanse" + xmlCPIInFile.ToString());
                                    processSRE(file_path, xmlCPIInFile);
                                    continue;
                                }
                                catch (Exception ex1)
                                {
                                    Utilities.LogError(ex1.Message);
                                }
                            }

                            if (transType.ToLower() == "hitresult")
                            {
                                try
                                {
                                    Utilities.AuditEvent("HITRESULT Message Processing...\n" + xmlCPIInFile.ToString(), true, _switchDatabase);
                                    KaresTransaction trans = new KaresTransaction();
                                    trans.KaresTransactionID = Guid.NewGuid();
                                    trans.TransactionText = xmlCPIInFile.ToString();
                                    trans.TransactionType = "HitResult";
                                    trans.TransDate = DateTime.Now;
                                    MessageFound = true;
                                    //xmlCPIInFile
                                    //check the response
                                    XElement hitresult = xmlCPIInFile.Descendants("hitResult").FirstOrDefault();
                                    XElement tcn = xmlCPIInFile.Descendants("tcn").FirstOrDefault();
                                    string TCN = Utilities.TruncateTCN(xmlCPIInFile);
                                    tcn.Value = TCN;
                                    XElement sid = xmlCPIInFile.Descendants("sidNo").FirstOrDefault();
                                    if (hitresult != null)
                                    {
                                        //store it anyway
                                        KaresRapsheet rapsheet = new KaresRapsheet();
                                        //if it exists then set rapsheet exists else false
                                        if (hitresult.Value.ToLower() == "hit")
                                        {
                                            rapsheet.RapSheetExists = true;
                                        }
                                        else
                                        {
                                            rapsheet.RapSheetExists = false;
                                        }
                                        rapsheet.CreatedDate = DateTime.Now;
                                        rapsheet.TCN = TCN;
                                        rapsheet.SID = sid.Value;                                            
                                        rapsheet.ArchiveDate = rapsheet.CreatedDate.AddDays(ConfigHelper.kares_rapsheet_retention);
                                        rapsheet.StateRapsheet = xmlCPIInFile.ToString();
                                        rapsheet.RapsheetID = Guid.NewGuid();
                                        //rapsheet.FBIRapsheet = string.Empty;
                                        Utilities.AddKaresRapsheet(rapsheet);
                                        
                                        //clean out rapsheet out of xml before sending to kares
                                        if (xmlCPIInFile.Descendants("rapSheet").Count() > 0)
                                        {
                                            xmlCPIInFile.Descendants("rapSheet").Remove();
                                            //now that this is cleaned ship it on up to them
                                        }

                                        CriminalHistoryAvailableRequest req = new CriminalHistoryAvailableRequest();
                                        req.CaseInformation = xmlCPIInFile.ToString();
                                        CriminalHistoryAvailableResponse res = client.CriminalHistoryAvailable(req);
                                        if (res.IsSuccessful)
                                        {
                                            trans.TransSuccess = true;
                                            trans.TransMessage = "Success";
                                        }
                                        else
                                        {
                                            trans.TransSuccess = false;
                                            trans.TransMessage = string.Join(",", res.Messages.Select(w => w.Text).ToArray());
                                        }

                                        Utilities.AddKaresTransaction(trans);
                                        Utilities.DeleteFile(file_path);
                                    }
                                    else
                                    {
                                    }
                                }
                                catch (Exception ex1)
                                {
                                    Utilities.LogError(ex1.Message);
                                }
                            }

                            if (transType.ToLower() == "rapback")
                            {
                                try
                                {
                                    Utilities.AuditEvent("RAPBACK Message Processing...\n" + xmlCPIInFile.ToString(), true, _switchDatabase);
                                    KaresTransaction trans = new KaresTransaction();
                                    trans.KaresTransactionID = Guid.NewGuid();
                                    trans.TransactionText = xmlCPIInFile.ToString();
                                    trans.TransactionType = "RAPBACK";
                                    trans.TransDate = DateTime.Now;
                                    MessageFound = true;
                                    //xmlCPIInFile
                                    //check the response
                                    XElement hitresult = xmlCPIInFile.Descendants("hitResult").FirstOrDefault();
                                    XElement tcn = xmlCPIInFile.Descendants("tcn").FirstOrDefault();
                                    string TCN = Utilities.TruncateTCN(xmlCPIInFile);
                                    tcn.Value = TCN;
                                    XElement sid = xmlCPIInFile.Descendants("sidNo").FirstOrDefault();
                                    if (hitresult != null)
                                    {
                                        //store it anyway
                                        KaresRapsheet rapsheet = new KaresRapsheet();
                                        //if it exists then set rapsheet exists else false
                                        if (hitresult.Value.ToLower() == "hit")
                                        {
                                            rapsheet.RapSheetExists = true;
                                        }
                                        else
                                        {
                                            rapsheet.RapSheetExists = false;
                                        }
                                        rapsheet.CreatedDate = DateTime.Now;
                                        rapsheet.TCN = TCN;
                                        rapsheet.SID = sid.Value;
                                        rapsheet.ArchiveDate = rapsheet.CreatedDate.AddDays(ConfigHelper.kares_rapsheet_retention);
                                        rapsheet.StateRapsheet = xmlCPIInFile.ToString();
                                        rapsheet.RapsheetID = Guid.NewGuid();
                                        //rapsheet.FBIRapsheet = string.Empty;
                                        Utilities.AddKaresRapsheet(rapsheet);

                                        //clean out rapsheet out of xml before sending to kares
                                        if (xmlCPIInFile.Descendants("rapSheet").Count() > 0)
                                        {
                                            xmlCPIInFile.Descendants("rapSheet").Remove();
                                            //now that this is cleaned ship it on up to them
                                        }

                                        CriminalHistoryAvailableRequest req = new CriminalHistoryAvailableRequest();
                                        
                                        req.CaseInformation = xmlCPIInFile.ToString();
                                        CriminalHistoryAvailableResponse res = client.CriminalHistoryAvailable(req);
                                        if (res.IsSuccessful)
                                        {
                                            trans.TransSuccess = true;
                                            trans.TransMessage = "Success";
                                        }
                                        else
                                        {
                                            trans.TransSuccess = false;
                                            trans.TransMessage = string.Join(",", res.Messages.Select(w => w.Text).ToArray());
                                        }

                                        Utilities.AddKaresTransaction(trans);
                                        Utilities.DeleteFile(file_path);
                                    }
                                    else
                                    {
                                    }
                                }
                                catch (Exception ex1)
                                {
                                    Utilities.LogError(ex1.Message);
                                }
                            }

                            Utilities.LogEvent(xmlCPIInFile.ToString());
                            if (transType.ToLower() == "addr")
                            //     if (checkReader.ToLower().IndexOf("<type-of-trans>addr</type-of-trans>") > 0)
                            {
                                try
                                {
                                    MessageFound = true;
                                    Utilities.AuditEvent("New Arrest Message Processing...\n" + xmlCPIInFile.ToString(), true, _switchDatabase);
                                    Utilities.LogEvent("About to run processAddr");
                                    processADDR(file_path, xmlCPIInFile);
                                    continue;
                                }
                                catch (Exception ex2)
                                {
                                    Utilities.LogError(ex2.Message);
                                }
                            }

                            if (transType.ToLower() == "appd")
                            //     if (checkReader.ToLower().IndexOf("<type-of-trans>addr</type-of-trans>") > 0)
                            {
                                try
                                {
                                    MessageFound = true;
                                    Utilities.AuditEvent("APPd Processing...\n" + xmlCPIInFile.ToString(), true, _switchDatabase);
                                    Utilities.LogEvent("About to run processAPPD");
                                    processAPPD(file_path, xmlCPIInFile);
                                    continue;
                                }
                                catch (Exception ex2)
                                {
                                    Utilities.LogError(ex2.Message);
                                }
                            }

                            if (transType.ToLower() == "appk")
                            //     if (checkReader.ToLower().IndexOf("<type-of-trans>addr</type-of-trans>") > 0)
                            {
                                try
                                {
                                    MessageFound = true;
                                    Utilities.AuditEvent("New Applicant Message Processing...\n" + xmlCPIInFile.ToString(), true, _switchDatabase);
                                    Utilities.LogEvent("About to run processAppk");
                                    File.Delete(file_path);
                                    processAPPK(file_path, xmlCPIInFile);
                                    continue;
                                }
                                catch (Exception ex2)
                                {
                                    Utilities.LogError(ex2.Message);
                                }
                            }

                            if (transType.ToLower() == "desc")
                            //     if (checkReader.ToLower().IndexOf("<type-of-trans>addr</type-of-trans>") > 0)
                            {
                                //really just testing
                                try
                                {
                                    MessageFound = true;
                                    Utilities.AuditEvent("New TEST Applicant Message Processing...\n" + xmlCPIInFile.ToString(), true, _switchDatabase);
                                    Utilities.LogEvent("About to run processAppk");
                                    //File.Delete(file_path);
                                    processDESC(file_path, xmlCPIInFile);
                                    continue;
                                }
                                catch (Exception ex2)
                                {
                                    Utilities.LogError(ex2.Message);
                                }
                            }

                            if (transType.ToLower() == "cea")
                            //     if (checkReader.ToLower().IndexOf("<type-of-trans>addr</type-of-trans>") > 0)
                            {
                                try
                                {
                                    MessageFound = true;
                                    Utilities.AuditEvent("New Applicant Message Processing...\n" + xmlCPIInFile.ToString(), true, _switchDatabase);
                                    Utilities.LogEvent("About to run processAppk");
                                    File.Delete(file_path);
                                    processCCHCEA(file_path, xmlCPIInFile);
                                    continue;
                                }
                                catch (Exception ex2)
                                {
                                    Utilities.LogError(ex2.Message);
                                }
                            }

                            if (transType.ToLower() == "disposition")
                            //  if (checkReader.ToLower().IndexOf("<cnet_fullname>") > 0)
                            {
                                try
                                {
                                    MessageFound = true;
                                    //Utilities.AuditEvent("New Disposition Message Processing...\n" + checkReader, true);
                                    Utilities.LogEvent("About to run processDispo");
                                    Utilities.LogEvent(_switchDatabase);
                                    processDispo(file_path, xmlCPIInFile);
                                    continue;
                                }
                                catch (Exception ex2)
                                {
                                    Utilities.LogError(ex2.Message);
                                }
                            }

                            if (transType.ToLower() == "sid_correction")
                            {
                                try
                                {
                                    MessageFound = true;
                                    //string isSuccess = xmlCPIInFile.Descendants("header").Attributes("success").Single().Value;

                                    //if (isSuccess == "false")
                                    //    Utilities.AuditEvent("Invalid SID Message Processing...\n" + xmlCPIInFile.ToString(), false, _switchDatabase);

                                    DataSet ds = new DataSet();
                                    ds.ReadXml(file_path);
                                    aoc_web_service.CCH c = new aoc_web_service.CCH();
                                    c.Url = _aoc_url;
                                    //c.Timeout = 1800000;
                                    //c.Discover();
                                    //c.UpdateSID(ds);
                                    Utilities.DeleteFile(file_path);
                                    continue;
                                }
                                catch (Exception ex2)
                                {
                                    Utilities.LogError(ex2.Message);
                                }
                            }

                            if (transType.ToLower().EndsWith("s") || transType.ToLower().EndsWith("e"))
                            {

                                processGenericResponse(file_path, xmlCPIInFile, transType);
                                Utilities.DeleteFile(file_path);
                                continue;
                            }

                            if (!MessageFound)
                            {
                                //changed 11/30/2013  log this to the database now
                                Utilities.DeleteFile(file_path);
                                Utilities.AuditEvent("Unrecognized message format from CPI...\n" + xml, false, _switchDatabase);
                            }

                            try
                            {
                                Utilities.AddAfisWorkflowTransaction(xml, _switchDatabase, MessageFound, "CPI");
                            }
                            catch
                            {
                            }

                            Thread.Sleep(1000);
                        }
                    }
                    catch (Exception inner_ex)
                    {
                        Utilities.LogError(inner_ex.Message);
                        Utilities.LogError(inner_ex.StackTrace);
                    }
                }
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }

        private void processDESC(string file_path, XDocument outFile)
        {
            try
            {
                CData _logData = this.SwitchDatabaseConnection;

                // string isSuccess = outFile.Descendants("header").Attributes("success").Single().Value;
                string TCN = "none";
                try
                {
                    TCN = outFile.Descendants("tcn").Single().Value;
                }
                catch
                {
                }
                DateTime dDOB = new DateTime(1900,1,1);
                try
                {
                    string dValue = outFile.Descendants("dob").Single().Value;
                    dDOB = Utilities.getDatefromAfisString(dValue);
                    //dDOB = DateTime.Parse( );
                }
                catch
                {
                }
                //start here for return from CPI.
                
                Utilities.AuditEvent("File Returned:\n" + outFile.ToString(), true, _switchDatabase);

                //email it			
                string MessageType = "DESC";

                if (!Utilities.ProcessOutboundAfisMessage(outFile, MessageType, TCN, _mailto, _mailfrom, _smtpServer))
                {
                    return;

                }


               
                Utilities.AddStatistic(outFile.ToString(), true, "Applicant", dDOB, "", "", "", new CData(_switchDatabase, true), "", DateTime.Now);
                //delete the attachment file

                // TODO: log it
                //delete the data file
                //Utilities.UpdateStatistic(TCN,this.SwitchDatabaseConnection);                    
                Utilities.DeleteFile(file_path);
                //}
                //else
                //{
                //    Utilities.AuditEvent("File Returned failed:\n" + outFile.ToString(), false, _switchDatabase);
                //}
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }

        private void processSRE(string file_path, XDocument outFile)
        {
            try
            { 
                CData _searchData = new CData(_database, true);
                CData _logData = this.SwitchDatabaseConnection;
                
                // string isSuccess = outFile.Descendants("header").Attributes("success").Single().Value;
                string TCN = outFile.Descendants("tcn").Single().Value;
                //start here for return from CPI.

                //if (isSuccess == "true")
                //{
                Utilities.AuditEvent("File Returned:\n" + outFile.ToString(), true, _switchDatabase);

                //email it			

                string MessageType = "SRE";
                if (!Utilities.ProcessOutboundAfisMessage(outFile, MessageType, TCN,_mailto,_mailfrom,_smtpServer))
                {
                    //message needs to be resent
                    return;
                }

                DateTime dDOB = new DateTime(1900, 1, 1);
                    
                Utilities.AddStatistic(outFile.ToString(), true, "Name Query Response", dDOB, "", "", "", new CData(_switchDatabase, true), "", DateTime.Now);
                //delete the attachment file
                    
                // TODO: log it
                //delete the data file
                //Utilities.UpdateStatistic(TCN,this.SwitchDatabaseConnection);                    
                Utilities.DeleteFile(file_path);
                //}
                //else
                //{
                //    Utilities.AuditEvent("File Returned failed:\n" + outFile.ToString(), false, _switchDatabase);
                //}
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }
  
        

        private void processADDR(string file_path, XDocument outFile)
        {
            try
            {
                //receive from CPI Message
                bool sendFBI = false;
                string isSuccess = outFile.Descendants("header").Attributes("success").First().Value;
                string TCN = outFile.Descendants("tcn").First().Value;

                bool dnaFlagExists = outFile.Descendants("dnaRequired").Any();
               bool dnaRequired = false;
                if (dnaFlagExists)
                {

                    string isDnaRequired = outFile.Descendants("dnaRequired").First().Value;
                    if (isDnaRequired == "Y")
                        dnaRequired = true;
                }
                    

                try
                {
                    string sendToFBI = outFile.Descendants("cchSendToFbi").First().Value;
                    Utilities.AuditEvent("sendToFbi = " + sendToFBI + "xml: " + outFile.ToString(), true);
                    if (sendToFBI == "Y")
                        sendFBI = true;
                }
                catch
                {
                }
             
                DataSet ds = new DataSet();
                StringReader sw = new StringReader(outFile.ToString());               
                ds.ReadXml(sw);

                if (isSuccess == "true")
                {
                    Utilities.sendADDSEX(TCN, _smtpServer, _templateLocation, _mailto, _tempStoragePath, _mailfrom, sendFBI,dnaRequired);                           //so success audit
                    //set success audit
                    Utilities.AuditEvent("Success Message sent to Afis:" + _mailto, true, _switchDatabase);
                    Utilities.AuditEvent("NEW ARREST:" + outFile.ToString(), true, _switchDatabase);
                    string dob = string.Empty;
                    string suffix_name = string.Empty;
                    string strDATE = string.Empty;
                    string County = Utilities.getCountyFromAfis(ds);
                    string Gender = Utilities.getGenderFromAfis(ds);
                    DateTime DOB = Utilities.getDOBFromAfis(ds);
                    string Race = Utilities.getRaceFromAfis(ds);

                    DateTime dDOB = Utilities.getDatefromAfisString(dob);
                    Utilities.AddStatistic(outFile.ToString(), true, "Arrest", DOB, Gender, Race, County, this.SwitchDatabaseConnection, "", DateTime.Now);
                    //TO DO Don't do this Removed 12/16/2013
                    //Utilities.sendAOCArrest(ds,ConfigurationManager.AppSettings["aoc_url"]);
                    // and only do this.
                    ProcessSetCourtTrap(outFile.ToString());
                }
                else
                {
                    //TO DO RECREATE THIS
                    //     string sys_error = "System Error";
                    //   FailArrestToAfis(TCN, sys_error);
                    //place this data in validation queue in the switch database
                    //SOMETHING WRONG WITH ADDR
                    //send success no FBI email//send success email changed AFIS expects only one email per ADDR
                    //Utilities.sendADDS(ds, _smtpServer, _templateLocation, _mailto, _tempStoragePath, _mailfrom, false);                           //so success audit
                    //set success audit
                    Utilities.AuditEvent("Success Mail not sent to Afis. \nItem is in validation\n Do not send to FBI", true, _switchDatabase);
                    string reason = string.Empty;
                    CData d = this.SwitchDatabaseConnection;
                    DataSet ds2 = new DataSet();
                    string sql = "Select * from tbAfisRefusedArrests";
                    ds2 = d.GetEmptyDataSet(sql, "Arrests", ds2, false);
                    DataTable dt = ds2.Tables["Arrests"];
                    DataRow dr = dt.NewRow();
                    
                    try
                    {
                        reason = string.Empty;

                        var col = outFile.Descendants("errorMessage");
                        foreach (var xObj in col)
                        {
                            reason += xObj.Value.ToString() + ";";
                        }
                        // don't do this any longer Arrests have been lost
                        /*
                        if (reason.Contains("DUPLICATE FINGERPRINT SUBMISSION"))
                        {
                        //just drop it on the floor
                        try
                        {
                        Utilities.DeleteFile(file_path);
                        }
                        catch {}
                        return;
                        }
                        */
                    }
                    catch
                    {
                    }

                    dr[1] = DateTime.Now;
                    dr[2] = outFile.ToString();
                    dr[3] = reason;
                    dt.Rows.Add(dr);
                    d.SaveDataTable(sql, "Arrests", ds2, false);
                    Utilities.AuditEvent("Item is in validation\n " + reason, true, _switchDatabaseConnection);
                }
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
            try
            {
                Utilities.DeleteFile(file_path);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }


        private void processAPPD(string file_path, XDocument outFile)
        {
            try
            {
                //receive from CPI Message
                bool sendFBI = false;
                string isSuccess = outFile.Descendants("header").Attributes("success").First().Value;
                string TCN = outFile.Descendants("tcn").First().Value;

                

                try
                {
                    string sendToFBI = outFile.Descendants("cchSendToFbi").First().Value;
                    Utilities.AuditEvent("sendToFbi = " + sendToFBI + "xml: " + outFile.ToString(), true);
                    if (sendToFBI == "Y")
                        sendFBI = true;
                }
                catch
                {
                }

                DataSet ds = new DataSet();
                StringReader sw = new StringReader(outFile.ToString());
                ds.ReadXml(sw);

                if (isSuccess == "true")
                {
                    //Utilities.sendADDSEX(TCN, _smtpServer, _templateLocation, _mailto, _tempStoragePath, _mailfrom, sendFBI, dnaRequired);                           //so success audit
                    //set success audit
                    
                    Utilities.AuditEvent("NEW APPLICANT:" + outFile.ToString(), true, _switchDatabase);
                    string dob = string.Empty;
                    string suffix_name = string.Empty;
                    string strDATE = string.Empty;
                    string County = Utilities.getCountyFromAfis(ds);
                    string Gender = Utilities.getGenderFromAfis(ds);
                    DateTime DOB = Utilities.getDOBFromAfis(ds);
                    string Race = Utilities.getRaceFromAfis(ds);

                    DateTime dDOB = Utilities.getDatefromAfisString(dob);
                    Utilities.AddAfisWorkflowTransaction(outFile.ToString(),_switchDatabase,true,"CPI");
                    Utilities.AddStatistic(outFile.ToString(), true, "APPLICANT", DOB, Gender, Race, County, this.SwitchDatabaseConnection, "", DateTime.Now);
                    //TO DO Don't do this Removed 12/16/2013
                    //Utilities.sendAOCArrest(ds,ConfigurationManager.AppSettings["aoc_url"]);
                    // and only do this.
                    //ProcessSetCourtTrap(outFile.ToString());
                }
                else
                {
                   Utilities.AddAfisWorkflowTransaction(outFile.ToString(),_switchDatabase,false,"CPI");                    
                    
                }
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
            try
            {
                Utilities.DeleteFile(file_path);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }

        private void processAPPK(string file_path, XDocument outFile)
        {
            try
            {
                //receive from CPI Message
                //string TCN = outFile.Descendants("tcn").Single().Value;
                DataSet ds = new DataSet();
                StringReader sw = new StringReader(outFile.ToString());
                string xml = outFile.ToString();
                ds.ReadXml(sw);

                Utilities.sendAPPKResponse(outFile, _mailto, _mailfrom, _smtpServer);                          
                //TO DO
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
            try
            {
                Utilities.DeleteFile(file_path);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }

        private void processGenericResponse(string file_path, XDocument outFile, string messageType)
        {
            try
            {
                //receive from CPI Message
                //string TCN = outFile.Descendants("tcn").Single().Value;
                DataSet ds = new DataSet();
                StringReader sw = new StringReader(outFile.ToString());
                string xml = outFile.ToString();
                ds.ReadXml(sw);

                Utilities.sendGenericResponse(outFile,messageType);
                //TO DO
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
            try
            {
                Utilities.DeleteFile(file_path);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }

        private void processCCHCEA(string file_path, XDocument outFile)
        {
            try
            {
                //receive from CPI Message
                //string TCN = outFile.Descendants("tcn").Single().Value;
                DataSet ds = new DataSet();
                StringReader sw = new StringReader(outFile.ToString());
                string xml = outFile.ToString();
                ds.ReadXml(sw);

                Utilities.sendCEAResponse(outFile, _mailto, _mailfrom, _smtpServer);
                //TO DO
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
            try
            {
                Utilities.DeleteFile(file_path);
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }

        private void ProcessSetCourtTrap(string xmlAddrData)
        {
            XDocument xmlAddrDoc = null;
            try
            {
                xmlAddrDoc = XDocument.Parse(xmlAddrData);
                string dob;
                dob = xmlAddrDoc.Descendants("dob").Single().Value;
                string Sex = xmlAddrDoc.Descendants("sex").Single().Value;
                string race = xmlAddrDoc.Descendants("race").Single().Value;
                string county = xmlAddrDoc.Descendants("poa").Single().Value;
                string ori = xmlAddrDoc.Descendants("ori").Single().Value;
                string citationNo = string.Empty;
                var citations = xmlAddrDoc.Descendants("citationNo");
                foreach (var citation in citations)
                {
                    string tempCitation = string.Empty;
                    try
                    {
                        tempCitation = citation.Value;
                        if (tempCitation.Trim().Length > 0)
                        {
                            citationNo = tempCitation;
                            break;
                        }
                    }
                    catch { }
                }
                string sidNo = xmlAddrDoc.Descendants("sidNo").Single().Value;
                string fullName = string.Empty;
                try
                {
                    string lastName = safeGetDescendantValue(xmlAddrDoc, "lastName");
                    string firstName = safeGetDescendantValue(xmlAddrDoc, "firstName");
                    string middleName = safeGetDescendantValue(xmlAddrDoc, "middleName");

                    if (lastName.Length > 0)
                    {
                        fullName = string.Format("{0}, {1} {2}", lastName, firstName, middleName).Trim();
                    }
                }
                catch
                {
                }

                DateTime DateArrested = DateTime.Now;
                try
                {
                    string strDateArrested = Convert.ToString(xmlAddrDoc.Descendants("dateArrested").Single().Value).ToLower();
                    DateArrested = Utilities.getDatefromAfisString(strDateArrested);
                }
                catch
                {
                }
                string TCN = xmlAddrDoc.Descendants("tcn").Single().Value;
                DateTime dDOB = Utilities.getDatefromAfisString(dob);
                Utilities.AddCourtTrap(xmlAddrData, sidNo, dDOB, this.SwitchDatabaseConnection, ori, citationNo, fullName, DateArrested);
                //Cache the dataset too
                //Utilities.CacheMessage(TCN, xmlAddrDoc.ToString(),this.SwitchDatabaseConnection);
            }
            catch
            {
            }
            finally
            {
                xmlAddrDoc = null;
            }
        }

        private string safeGetDescendantValue(XDocument doc, string name)
        {
            string ret = string.Empty;
            try
            {
                ret = doc.Descendants(name).First().Value;
            }
            catch
            {
            }
            return ret;
        }

        private void FailArrestToAfis(string TCN, string sys_error)
        {
            //send fail email
            Utilities.sendADDEEX(TCN, _smtpServer, _templateLocation, _mailto, _tempStoragePath, _mailfrom, sys_error);
            //do fail audit
            Utilities.AuditEvent("Fail Message Sent to Afis", false, _switchDatabase);
        }

        private void processDispo(string file_path, XDocument outFile)
        {
            try
            {
                string reason = safeGetDescendantValue(outFile, "errorMessage");
                string citation = safeGetDescendantValue(outFile, "chg_cit_num");
                
                Utilities.AuditEvent("File Return:\n" + outFile.ToString(), false, _switchDatabase);

                //if no citation dont save it
                if (citation != null && citation.Trim().Length > 0)
                    Utilities.SaveDispositionXMLforEval(outFile.ToString(), _switchDatabase, reason, citation);
                else
                    Utilities.LogError("Bad File for dispo?:" + outFile.ToString());
                Utilities.DeleteFile(file_path);
                //}
            }
            catch (Exception ex2)
            {
                Utilities.AuditEvent("Error in Disposition " + ex2.Message, false);
            }
        }
    }
}