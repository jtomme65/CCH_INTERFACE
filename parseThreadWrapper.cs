using System;
using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Data.SqlClient;
using System.Xml;
using System.Data;
using System.Xml.Linq;
using System.Linq;
using System.Configuration;
using Bcs.Integration.Services.BcsHost.Ky;
using CCH_AFIS.Managers;
using System.Collections.Generic;

namespace CCH_AFIS
{
    public class parseThreadWrapper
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
        private Thread _t = null;
        private string _aoc_forward_storage = "";
        private string _aoc_url = "";
        private ThreadPriority _ParsingPriority = ThreadPriority.Normal;

        private const string tcnKey = "tcn";
        private const string tcrKey = "tcr";
        private const char dashKey = '-';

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

        private string _CPIOutPath = string.Empty; // variable added on 8/13/2010

        public ThreadPriority ParsingPriority
        {
            get
            {
                return _ParsingPriority;
            }

            set
            {
                _ParsingPriority = value;
            }
        }

        public Thread MainThread
        {
            get
            {
                return _t;
            }
        }

        //public parseThreadWrapper(string path, string database, string switchDatabase, string mailto,
        //    string mailfrom, string tempStoragePath, string templateLocation, string smtpServer, string cch_identity, string aoc_forward_storage, string aoc_url, string jmsDatabase)
        //{
        //    _path = path;
        //    _database = database;
        //    _switchDatabase = switchDatabase;
        //    _mailfrom = mailfrom;
        //    _mailto = mailto;
        //    _tempStoragePath = tempStoragePath;
        //    _templateLocation = templateLocation;
        //    _smtpServer = smtpServer;
        //    _cch_identity = cch_identity;
        //    _jmsDatabase = jmsDatabase;

        //    _aoc_forward_storage = aoc_forward_storage;
        //    _aoc_url = aoc_url;
        //}

        //CPIOutPath added on 8/13/2010
        public parseThreadWrapper(string path, string switchDatabase, string mailto,
            string mailfrom, string tempStoragePath, string templateLocation, string smtpServer, string cch_identity, string aoc_forward_storage, string aoc_url, string jmsDatabase, string CPIOutPath)
        {
            _path = path;
           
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
            _CPIOutPath = CPIOutPath;
        }

        public void Start()
        {
            ThreadStart ts = new ThreadStart(runProcess);
            _t = new Thread(ts);
            _t.Priority = _ParsingPriority;
            _t.Start();
        }

        public void runProcess()
        {
            //used for parsingXML into dictionary
            string[] neededFields = new string[] { "TCN", "DATE","StateIdentificationNumber","LogicalRecordLength","ImageDesignationCharacter",
                                    "OriginatingAgencyCaseNumber","Name","SearchResultsFindings","ElectronicRapSheet","TypeOfTransaction", "ORI" };


            try
            {
                BcsHostKyClient client = new BcsHostKyClient();
                System.Threading.Thread.Sleep(500);
                DateTime startTime = DateTime.Now;
                while (true)
                {
                    long start = startTime.ToFileTimeUtc();
                    long now = DateTime.Now.ToFileTimeUtc();
                    long count = now - start;
                    TimeSpan timeChecker = new TimeSpan(count);
                    if (timeChecker.Minutes > 10)
                    {
                        Utilities.AuditEvent("Waiting for Beginning Transactions", true, _switchDatabase);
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
                            FileInfo fi = new FileInfo(file_path);
                            if (fi.LastAccessTime > DateTime.Now.AddSeconds(-15))
                            {
                                continue;

                            }
                            bool fileRead = false;
                            StreamReader sr;
                            string checkReader = "";
                            string fileName = Path.GetFileName(file_path);
                            
                            while (!fileRead)
                            {
                                //in case we try to get the file while its being read
                                // the following code added by ganesh on 9/21/2010
                                //end
                                try
                                {
                                    //sr = new StreamReader(file_path);
                                    //checkReader = sr.ReadToEnd();
                                    checkReader = File.ReadAllText(file_path);
                                    
                                    if (checkReader.Trim().Length == 0)
                                    {
                                        if (fi.LastAccessTime < DateTime.Now.AddSeconds(-45))
                                        {
                                            //plenty of time to deal with record.  If its still empty.  Delete it
                                            Utilities.AuditEvent("Empty Message Deleting Record...\n" + checkReader, true, this.SwitchDatabaseConnection);
                                            Utilities.DeleteFile(file_path);

                                        }
                                        else
                                        {
                                            
                                            continue;
                                        }



                                    }
                                    fileRead = true;
                                    //sr.Close();
                                }
                                catch
                                {
                                    continue;
                                }
                            }
                            
                            if (checkReader.Trim().Length == 0)
                            {

                                continue;
                            }

                            if (fileName.StartsWith("FORCE"))
                            {
                                RejectToAFIS(checkReader);
                                Utilities.DeleteFile(file_path);
                            }
                            else
                            {
                                //open the file read its contents
                                //if its an SRE then send it to the SRE Process
                                //to do during process of ADDR read the file and determine which it is
                                // for now we just send it to SRE
                                XDocument mainParsedDocument = null;

                                try
                                {
                                    mainParsedDocument = XDocument.Parse(checkReader);

                                }
                                catch (Exception ex)
                                {
                                    Utilities.LogError(ex);

                                }
                                
                                Dictionary<string, string> parsedIncomingDictionary = Utilities.extractDictionaryQuery(file_path, neededFields);



                                bool MessageFound = false;
                                Utilities.AddAfisWorkflowTransaction(checkReader, _switchDatabase, true, "AFIS");
                                if (checkReader.ToLower().IndexOf("<type-of-trans>srcr</type-of-trans>") > 0)
                                {
                                    try
                                    {
                                        Utilities.AuditEvent("Query Message Processing...\n" + checkReader, true, this.SwitchDatabaseConnection);
                                        MessageFound = true;
                                        //write the file as is exactly to CPIOUtputQueue
                                        //File.Copy(
                                        //   processSRE(file_path); the following procedure commented on 8/13/2010

                                        string TCN;
                                        string strDATE;

                                        string dob;
                                        string last_name;
                                        string first_name;
                                        string middle_name;
                                        string suffix_name;

                                        if (Utilities.extractQuery(file_path, out dob, out last_name, out first_name, out middle_name,
                                            out suffix_name, out TCN, out strDATE))
                                        {
                                            DateTime dDOB = Utilities.getDatefromAfisString(dob);
                                            Utilities.AddStatistic(TCN + " " + checkReader.ToString(), false, "Name Query Response", dDOB, "", "", "", this.SwitchDatabaseConnection, "", DateTime.Now);
                                        }

                                        CopyToCPIFolder(file_path);
                                        continue;
                                    }
                                    catch (Exception ex1)
                                    {
                                        Utilities.LogError(ex1.Message);
                                    }
                                }

                                Utilities.LogEvent(checkReader);


                                

                                if (checkReader.ToLower().IndexOf("<type-of-trans>addr</type-of-trans>") > 0)
                                {
                                    try
                                    {
                                        MessageFound = true;
                                        Utilities.AuditEvent("New Arrest Message Processing...\n" + checkReader, true, _switchDatabase);
                                        Utilities.LogEvent("About to run processAddr");

                                        
                                        processADDR(file_path, checkReader.ToString());
                                        continue;
                                    }
                                    catch (Exception ex2)
                                    {
                                        Utilities.LogError(ex2.Message);
                                    }
                                }

                                if (checkReader.ToLower().IndexOf("<type-of-trans>ksre</type-of-trans>") > 0 )
                                {
                                    try
                                    {
                                        MessageFound = true;
                                        Utilities.AuditEvent("KSRE Processing...\n" + checkReader, true, _switchDatabase);
                                        Utilities.LogEvent("About to run processKSRE");
                                        if (ConfigHelper.AutoSendSuccess)
                                        {
                                            Utilities.sendGenericAfisResponse(parsedIncomingDictionary["TCN"], parsedIncomingDictionary["DATE"], string.Empty, string.Empty, _mailto, _mailfrom, _smtpServer,
                                                "KSRES", true);
                                        }
                                        processOther(file_path, checkReader.ToString());

                                        continue;
                                    }
                                    catch (Exception ex2)
                                    {
                                        Utilities.LogError(ex2.Message);
                                    }
                                }
                                //bogus kares files showing up
                                //new IRS fun thing KRS 194A.062 CHFS IRS 1075 RETAINED
                                //if (checkReader.IndexOf("<reasonFingerprinted>CMS NBCP 6201") > 0 || checkReader.IndexOf("<reasonFingerprinted>KRS 199.8965") > 0 ||  checkReader.IndexOf("<reasonFingerprinted>AFFORDABLE CARE ACT (ACA)") > 0)
                                if ((checkReader.IndexOf("<reasonFingerprinted>KRS 194A.062 CHFS IRS 1075 RETAINED") > 0
                                    || checkReader.IndexOf("<reasonFingerprinted>CMS NBCP 6201") > 0
                                    || checkReader.IndexOf("<reasonFingerprinted>KRS 199.8965") > 0 
                                    || checkReader.IndexOf("<reasonFingerprinted>AFFORDABLE CARE ACT (ACA)") > 0) && checkReader.ToLower().IndexOf("<type-of-trans>appd</type-of-trans>") > 0)
                                {
                                    //check for "yourNo"  if its empty move on
                                    bool karesIdFound = false;
                                    var ks = mainParsedDocument.Descendants("yourNo");
                                    foreach (var k in ks)
                                    {
                                        try
                                        {

                                            if (k.Value.Trim().Length > 0)
                                            {

                                                karesIdFound = true;

                                            }

                                        }
                                        catch { }

                                    }
                                    if (karesIdFound)
                                    {
                                        try
                                        {
                                            MessageFound = true;
                                            Utilities.AuditEvent("New Kares Processing APPD...\n" + checkReader, true);
                                            Utilities.LogEvent("About to run process APPD kares fingerprint received");
                                            Utilities.LogEvent(_switchDatabase);
                                            //TODO MAKE SUIRE TO REMOVE THIS
                                            processKaresFingerprintsTaken(file_path, checkReader.ToString(), false);
                                            if (ConfigHelper.AutoSendSuccess)
                                            {
                                                Utilities.sendGenericAfisResponse(parsedIncomingDictionary["TCN"], parsedIncomingDictionary["DATE"], string.Empty, string.Empty, _mailto, _mailfrom, _smtpServer,
                                                    "APPDS", true);
                                            }
                                            continue;
                                        }
                                        catch (Exception ex2)
                                        {
                                            Utilities.LogError(ex2.Message);
                                        }
                                    }
                                }

                                if (checkReader.ToLower().IndexOf("<type-of-trans>appd</type-of-trans>") > 0)
                                {
                                    try
                                    {
                                        MessageFound = true;
                                        
                                        Utilities.LogEvent("About to run processAPPD");
                                        
                                        bool skipWhiteListCheck = false;
                                        var HAZcheck = string.Empty;
                                        if (parsedIncomingDictionary.ContainsKey("ORI"))
                                        {
                                            //witelist interceptor
                                            HAZcheck = parsedIncomingDictionary["ORI"];
                                            skipWhiteListCheck = HAZcheck.Equals("KYHAZ000Z");
                                        }
                                        if (ConfigHelper.AutoSendSuccess || skipWhiteListCheck)
                                        {

                                            Utilities.sendGenericAfisResponse(parsedIncomingDictionary["TCN"], parsedIncomingDictionary["DATE"], string.Empty, string.Empty, _mailto, _mailfrom, _smtpServer,
                                                "APPDS", true);
                                        }
                                        processOther(file_path, checkReader.ToString(),skipWhiteListCheck);
                                        
                                        continue;
                                    }
                                    catch (Exception ex2)
                                    {
                                        Utilities.LogError(ex2.Message);
                                    }
                                }

                                if (checkReader.ToLower().IndexOf("<type-of-trans>cea</type-of-trans>") > 0)
                                {
                                    try
                                    {
                                        MessageFound = true;
                                        Utilities.AuditEvent("CEA Check Processing...\n" + checkReader, true, _switchDatabase);
                                        Utilities.LogEvent("About to run processCEA");
                                        processOther(file_path, checkReader.ToString());
                                        continue;
                                    }
                                    catch (Exception ex2)
                                    {
                                        Utilities.LogError(ex2.Message);
                                    }
                                }

                                if (checkReader.ToLower().IndexOf("<type-of-trans>errt</type-of-trans>") > 0)
                                {
                                    try
                                    {
                                        MessageFound = true;
                                        Utilities.AuditEvent("ERRT Processing...\n" + checkReader, true, _switchDatabase);
                                        Utilities.LogEvent("About to run processERRT");
                                        if (ConfigHelper.AutoSendSuccess)
                                        {

                                            Utilities.sendGenericAfisResponse(parsedIncomingDictionary["TCN"], parsedIncomingDictionary["DATE"], string.Empty, string.Empty, _mailto, _mailfrom, _smtpServer,
                                                "ERRTS", true);
                                        }
                                        processOther(file_path, checkReader.ToString());
                                        continue;
                                    }
                                    catch (Exception ex2)
                                    {
                                        Utilities.LogError(ex2.Message);
                                    }
                                }

                                if (checkReader.ToLower().IndexOf("<cnet_fullname>") > 0 )
                                {
                                    try
                                    {
                                        MessageFound = true;
                                        //Utilities.AuditEvent("New Disposition Message Processing...\n" + checkReader, true);
                                        Utilities.LogEvent("About to run processDispo");
                                        Utilities.LogEvent(_switchDatabase);
                                        processDispo(file_path, checkReader.ToString());
                                        continue;
                                    }
                                    catch (Exception ex2)
                                    {
                                        Utilities.LogError(ex2.Message);
                                    }
                                }

                                if(checkReader.Contains("<Dispositions messageType=\""))
                                {
                                    try
                                    {
                                        MessageFound = true;
                                        //Utilities.AuditEvent("New Disposition Message Processing...\n" + checkReader, true);
                                        Utilities.LogEvent("About to run processDispo");
                                        Utilities.LogEvent(_switchDatabase);
                                        processSupplementalDispo(file_path, checkReader.ToString());
                                        continue;
                                    }
                                    catch (Exception ex2)
                                    {
                                        Utilities.LogError(ex2.Message);
                                    }



                                }

                                if (checkReader.ToLower().IndexOf("msg_type = \"sid_correction\"") > 0)
                                {
                                    try
                                    {
                                        MessageFound = true;
                                        Utilities.AuditEvent("Invalid SID Message Processing...\n" + checkReader, true, _switchDatabase);
                                        Utilities.LogEvent("About to run send to AOC");
                                        //the following code to copy to the CPI folder.
                                        CopyToCPIFolder(file_path);                                        
                                        continue;
                                    }
                                    catch (Exception ex2)
                                    {
                                        Utilities.LogError(ex2.Message);
                                    }
                                }

                                

                                if (checkReader.ToLower().IndexOf("<type-of-trans>sre</type-of-trans>") > 0)
                                {
                                    Utilities.AuditEvent("SRE Processing...\n" + checkReader, true, _switchDatabase);
                                    Utilities.LogEvent("About to run processSRE");
                                    
                                    try
                                    {
                                        MessageFound = true;
                                        KaresTransaction trans = new KaresTransaction();
                                        trans.KaresTransactionID = Guid.NewGuid();
                                        trans.TransactionText = checkReader;
                                        trans.TransactionType = "HitResult";
                                        trans.TransDate = DateTime.Now;
                                        trans.TransMessage = "No message sent to KARES or FBI NOHIT";

                                        MessageFound = true;
                                        XDocument sreDoc = XDocument.Parse(checkReader);
                                                                                
                                        //check the response
                                        //TODO Fix this........
                                        XElement fbirapsheet = sreDoc.Descendants("ElectronicRapSheet").FirstOrDefault();
                                        XElement karesID = sreDoc.Descendants("OriginatingAgencyCaseNumber").FirstOrDefault();
                                        //string tcnval = TruncateTCN(sreDoc);
                                        //tcn.Value = tcnval;
                                        bool karesFBIRapSheetExists = false;
                                        if (fbirapsheet != null && karesID != null && karesID.Value.Trim() != string.Empty )
                                        {
                                            //if hit store the rapsheet in the database
                                            if (!fbirapsheet.Value.Contains("INDIVIDUAL HAS REVEALED NO PRIOR ARREST"))
                                            {
                                                //look to see if it exists first
                                                KaresRapsheet rapsheet = new KaresRapsheet();
                                                rapsheet.CreatedDate = DateTime.Now;
                                                //rapsheet.TCN = tcn.Value;
                                                rapsheet.KaresID = karesID.Value;
                                                //rapsheet.SID = sid.Value;
                                                rapsheet.ArchiveDate = rapsheet.CreatedDate.AddDays(ConfigHelper.kares_rapsheet_retention);
                                                rapsheet.FBIRapsheet = checkReader;
                                                rapsheet.RapsheetID = Guid.NewGuid();
                                                if(parsedIncomingDictionary.ContainsKey("StateIdentificationNumber"))
                                                    rapsheet.SID = parsedIncomingDictionary["StateIdentificationNumber"];
                                                //rapsheet.TCN = d["TCN"];
                                                //rapsheet.FBIRapsheet = string.Empty;
                                                bool matchFound =  Utilities.AddKaresRapsheetByKaresID(rapsheet);
                                                if(!matchFound)
                                                {
                                                    KaresTransaction ktrans = new KaresTransaction();
                                                    ktrans.TransSuccess = false;
                                                    ktrans.TransMessage = string.Format( "SRE Received no matching State RapSheet for KARES ID: {0}",karesID);
                                                    ktrans.TransactionType = "FBI Failed Response";
                                                    ktrans.TransDate = DateTime.Now;
                                                    ktrans.TransactionText = checkReader;
                                                    ktrans.KaresTransactionID = Guid.NewGuid();

                                                    Utilities.AddKaresTransaction(ktrans);
                                                }
                                                
                                                
                                                    
                                            }
                                            //clean out rapsheet out of xml before sending to kares

                                            if (sreDoc.Descendants("ElectronicRapSheet").Count() > 0)
                                            {
                                                sreDoc.Descendants("ElectronicRapSheet").Remove();
                                                //now that this is cleaned ship it on up to them
                                            }
                                            if (karesFBIRapSheetExists)
                                            {
                                                CriminalHistoryAvailableRequest req = new CriminalHistoryAvailableRequest();
                                                req.CaseInformation = sreDoc.ToString();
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
                                            }
                                            
                                            Utilities.AddKaresTransaction(trans);
                                            
                                        }
                                        else
                                        {
                                        }
                                        //AUTO SEND CODE. Remove after CPI Work
                                        if (ConfigHelper.AutoSendSuccess)
                                        {

                                            Utilities.sendGenericAfisResponse(parsedIncomingDictionary["TCN"], parsedIncomingDictionary["DATE"], string.Empty, string.Empty, _mailto, _mailfrom, _smtpServer,
                                                "SRES", true);
                                        }
                                        processOther(file_path, checkReader.ToString());
                                        Utilities.DeleteFile(file_path);
                                    }
                                    catch (Exception ex1)
                                    {
                                        Utilities.LogError(ex1.Message);
                                    }
                                }

                                if (!MessageFound)
                                {
                                    //changed 11/30/2013  log this to the database now
                                    Utilities.DeleteFile(file_path);
                                    Utilities.AuditEvent("Unrecognized message format from AFIS...\n" + checkReader, false, _switchDatabase);
                                }

                                try
                                {
                                    Utilities.AddAfisWorkflowTransaction(checkReader, _switchDatabase, MessageFound, "AFIS");
                                }
                                catch
                                {
                                }
                                //  Thread.Sleep(5000);
                            }
                        }

                        Thread.Sleep(1000);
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

        private void CopyToCPIFolder(string filePath)
        {
            //copy the file to the CPIOut folder. Code added on 8/13/2010
            XDocument xdoc = XDocument.Load(filePath);

            try
            {
                xdoc.Descendants("errors").Remove();
                xdoc.Descendants("header").Attributes("success").Remove();
            }
            catch
            {
            }
            XElement xe = null;

            if (xdoc.Descendants("case-information").Count() > 0)
            {
                xe = xdoc.Descendants("case-information").Single();
            }
            else
            {
                xe = XElement.Parse(xdoc.ToString());
            }
            string fileName = Path.GetFileName(filePath);
            try
            {
                File.WriteAllText(_CPIOutPath + fileName, xe.ToString());
            }
            catch
            {
                File.Copy(filePath, _CPIOutPath + fileName, true);
            }
              
            Utilities.DeleteFile(filePath);
        }

        

        private const string kares_inbound_path_key = "kares_afis_inbound_path";

        private const string kares_service_user_key = "kares_service_user";
        private const string kares_service_password_key = "kares_service_password";

        private void CopyToKaresOutboundFolder(string filePath)
        {
            //copy the file to the CPIOut folder. Code added on 8/13/2010
            XDocument xdoc = XDocument.Load(filePath);
            XDocument xdocForCPI = XDocument.Load(filePath);

            //fix the tcn
            
            XElement TCN = xdoc.Descendants(tcnKey).First();
            SplitFirstSectionOfTCRTCN(TCN);
            try
            {
                if (xdoc.Descendants(tcrKey).Count() > 0)
                {
                    XElement TCR = xdoc.Descendants(tcrKey).First();
                    SplitFirstSectionOfTCRTCN(TCR);
                }
            }
            catch { }
            string userName = ConfigurationManager.AppSettings[kares_service_user_key];
            string userPassword = ConfigurationManager.AppSettings[kares_service_password_key];

            KaresTransaction trans = new KaresTransaction();
            trans.KaresTransactionID = Guid.NewGuid();
            trans.TransactionText = xdoc.ToString();
            trans.TransactionType = "FingerprintsTaken";
            trans.TransDate = DateTime.Now;

            BcsHostKyClient client = new BcsHostKyClient();

            
            

            client.ClientCredentials.UserName.UserName = userName;
            client.ClientCredentials.UserName.Password = userPassword;

            string outPath = ConfigurationManager.AppSettings[kares_inbound_path_key];
            
            XElement xe = null;
            
            xe = XElement.Parse(xdocForCPI.ToString());
            try
            {
                FingerprintsTakenRequest request = new FingerprintsTakenRequest();
                request.CaseInformation = xdoc.ToString();
                //passing sidno booking id 
                FingerprintsTakenResponse res = null;
                try
                {
                    res = client.FingerprintsTaken(request);
                    
                    trans.TransSuccess = true;
                    trans.TransMessage = "Success";
                }
                catch (Exception ex)
                {
                    trans.TransSuccess = false;
                    trans.TransMessage = ex.Message + " " + ex.StackTrace;
                    ErrorLog.write("unable to communicate with kares server to send response");
                    Utilities.AuditEvent("unable to communicate with kares server to send response:" + xdoc.ToString(),false);
                }

                if (res == null || !res.IsSuccessful)
                {
                    trans.TransSuccess = false;
                    if (res != null)
                    {
                        StringWriter text = new StringWriter();
                        text.WriteLine("Unable to send response to Kares");
                        for (int i = 0; i < res.Messages.Length; i++)
                        {
                            text.WriteLine(res.Messages[i].Text);
                        }
                        //ErrorLog.write(text.ToString());
                        text.WriteLine();
                        Utilities.AuditEvent(text.ToString() + xdoc.ToString(), false);
                        // Console.WriteLine(text.ToString());

                        trans.TransMessage = text.ToString();
                    }
                }
                else
                {
                    try 
                    {
                        //create the placeholder for the rapsheet if it sa kares trans
                        if (xdoc.Descendants("yourNo").Count() > 0)
                        {
                            string yourno = xdoc.Descendants("yourNo").First().Value;
                            KaresRapsheet rapsheet = new KaresRapsheet();
                            rapsheet.TCN = TCN.Value;
                            rapsheet.RapsheetID = Guid.NewGuid();
                            rapsheet.CreatedDate = DateTime.Now;
                            rapsheet.ArchiveDate = DateTime.Now.AddMonths(1);
                            rapsheet.KaresID = yourno;
                            Utilities.AddKaresRapsheet(rapsheet);
                        }
                    }
                    catch (Exception ex)
                    {
                        Utilities.LogError(ex);
                    }
                }
            }
            catch (Exception exKares)
            {
                ErrorLog.write(exKares.Message);
                ErrorLog.write(exKares.StackTrace);
            }
                
            string fileName = Path.GetFileName(filePath);
            try
            {
                Utilities.LogEvent("Writing to " + fileName + " " + xe.ToString());
                File.WriteAllText(outPath + fileName, xe.ToString());
            }
            catch
            {
                File.Copy(filePath, outPath + fileName, true);
            }
            Utilities.AddKaresTransaction(trans);
            //CopyToCPIFolderForKares(filePath);
            Utilities.DeleteFile(filePath);
        }
  
        private void SplitFirstSectionOfTCRTCN(XElement T)
        {
            string nodeValue = T.Value;
            if (nodeValue.IndexOf(dashKey) > 0)
            {
                string[] tokens = nodeValue.Split(dashKey);
                nodeValue = tokens[0];
                T.Value = nodeValue;
            }
        }

        private void processDispo(string file_path, string xmlString)
        {
            DataSet ds = new DataSet();

            try
            {
                Utilities.LogEvent("file path for Dispo is " + file_path);
                //create the DataSet

                Utilities.LogEvent("Initial Data about to be loaded");
                ds.ReadXml(file_path);
                Utilities.LogEvent("Initial Data Set loaded");
                if (ds.Tables.Count == 0)
                {
                    string newFileName = file_path.Replace(".xml", ".err");
                    File.Copy(file_path, file_path.Replace(".xml", ".err"));
                    Utilities.LogError("Invalid File Format in " + file_path + " renamed to " + newFileName);
                }
                else
                {
                    //FileCopy to CPI Directory. the following code added on 8/14/2010
                    Utilities.LogEvent(_switchDatabase + " is being Loaded");
                    CData dSwitch = this.SwitchDatabaseConnection;

                    Utilities.LogEvent(xmlString);
                    Utilities.processDisposition(ds, dSwitch, xmlString);

                    CopyToCPIFolder(file_path);
                }
            }
            catch (Exception ex)
            {
                //delete the disposition file
                try
                {
                    try
                    {
                        Utilities.LogError(ex.Message + ex.StackTrace);
                    }
                    catch
                    {
                    }
                    Utilities.DeleteFile(file_path);
                }
                catch
                {
                }
            }
        }

        private void processSupplementalDispo(string file_path, string xmlString)
        {
            DataSet ds = new DataSet();

            try
            {
                Utilities.LogEvent("file path for Other Dispo is " + file_path);
                //create the DataSet

                Utilities.LogEvent("Initial Data about to be loaded");
                ds.ReadXml(file_path);
                

                    CopyToCPIFolder(file_path);
                
            }
            catch (Exception ex)
            {
                //delete the disposition file
                try
                {
                    try
                    {
                        Utilities.LogError(ex.Message + ex.StackTrace);
                    }
                    catch
                    {
                    }
                    Utilities.DeleteFile(file_path);
                }
                catch
                {
                }
            }
        }

        private void processKaresFingerprintsTaken(string file_path, string xmlKares)
        {
            processKaresFingerprintsTaken(file_path, xmlKares, false);
        }

        private void processKaresFingerprintsTaken(string file_path, string xmlKares, bool dummyProcess)
        {
            if (!dummyProcess)
            {
                try
                {
                    ProcessDescResponsesToStatic(xmlKares);
                    CopyToKaresOutboundFolder(file_path);
                }
                catch (Exception ex)
                {
                    Utilities.LogError(ex.Message);
                    Utilities.LogError(ex.StackTrace);
                }
            }
            Utilities.DeleteFile(file_path);
        }

        private void processADDR(string file_path, string xmlAddr)
        {
            try
            {
                //load the file into a DataSet
                DataSet ds = Utilities.getArrestFromFile(file_path);

                //check for TEST TEST
                if (Utilities.IsTestRecord(ds))
                {
                    Exception ex_throw = new Exception("Test record found! \n Not submitted to CCH");
                    ex_throw.Source = "CCH_AFIS_INTERFACE2";
                    Utilities.sendADDE(ds, _smtpServer, _templateLocation, _mailto, _tempStoragePath, _mailfrom, ex_throw.Message);
                    throw ex_throw;
                }

                //if not a test send to CPI.....

                //copy the files to the CPIOut folder.

                if (ds.Tables.Count == 0)
                {
                    string newFileName = file_path.Replace(".xml", ".err");
                    File.Copy(file_path, file_path.Replace(".xml", ".err"));
                    Utilities.LogError("Invalid File Format in " + file_path + " renamed to " + newFileName);
                }
                else
                {
                    ProcessAddrToStatic(xmlAddr);
                    //ProcessSetCourtTrap(xmlAddr);
                    CopyToCPIFolder(file_path);
                }
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }

            Utilities.DeleteFile(file_path);
        }


        private void processOther(string file_path, string xmlAddr)
        {
            processOther(file_path, xmlAddr, false);
        }

        private void processOther(string file_path, string xmlAddr, bool skipCopying)
        {
            
                try
                {


                    Utilities.LogEvent(xmlAddr);
                    if (!skipCopying)
                    {
                        CopyToCPIFolder(file_path);
                    }

                }
                catch (Exception ex)
                {
                    Utilities.LogError(ex.Message);
                    Utilities.LogError(ex.StackTrace);
                }
            
            Utilities.DeleteFile(file_path);
        }

        private void RejectToAFIS(string xmlData)
        {
            XDocument xmlDoc = null;
            try
            {
                xmlDoc = XDocument.Parse(xmlData);
                string TCN = xmlDoc.Descendants("tcn").Single().Value;
                FailArrestToAfis(TCN, "System Error");
            }
            catch (Exception ex)
            {
            }
            finally
            {
                xmlDoc = null;
            }
        }

        private void FailArrestToAfis(string TCN, string sys_error)
        {
            //send fail email
            Utilities.sendADDEEX(TCN, _smtpServer, _templateLocation, _mailto, _tempStoragePath, _mailfrom, sys_error);
            //do fail audit
            Utilities.AuditEvent("Fail Message Sent to Afis", false, _switchDatabase);
        }

        private void ProcessAddrToStatic(string xmlAddrData)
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
            
                Utilities.AddStatistic(TCN + xmlAddrData, false, "Arrest", dDOB, Sex, race, county, this.SwitchDatabaseConnection, ori, DateArrested);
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

        private void ProcessDescResponsesToStatic(string xmlDescData)
        {
            XDocument xmlDescDoc = null;
            try
            {
                xmlDescDoc = XDocument.Parse(xmlDescData);
                
                string TCN = TruncateTCN(xmlDescDoc);
                
                DateTime transDate = DateTime.Now;
                Utilities.AddStatistic(TCN + xmlDescData, false, "FingerPrintsTaken", transDate, "", "", "", this.SwitchDatabaseConnection, "", transDate);
                //Cache the dataset too
                //Utilities.CacheMessage(TCN, xmlDescDoc.ToString(),this.SwitchDatabaseConnection);
            }
            catch
            {
            }
            finally
            {
                xmlDescDoc = null;
            }
        }
  
        private string TruncateTCN(XDocument xmlDescDoc)
        {
            string TCN = xmlDescDoc.Descendants("tcn").Single().Value;
            if (TCN.IndexOf("-") > 0)
            {
                string[] tokens = TCN.Split('-');
                TCN = tokens[0];
            }
            return TCN;
        }

        private void FailArrestToAfis(DataSet ds, string sys_error)
        {
            //send fail email
            Utilities.sendADDE(ds, _smtpServer, _templateLocation, _mailto, _tempStoragePath, _mailfrom, sys_error);
            //do fail audit
            Utilities.AuditEvent("Fail Message Sent to Afis", false, _switchDatabase);
        }

        private bool ValidateArrest(DataSet ds, out string reason)
        {
            try
            {
                Utilities.LogEvent("Line 206 Successful");
                DataTable dt = ds.Tables["descriptor-data"];

                string LastName = Convert.ToString(dt.Rows[0]["lastName"]).ToUpper();
                string FirstName = Convert.ToString(dt.Rows[0]["firstName"]).ToUpper();
                string MiddleName = Convert.ToString(dt.Rows[0]["middleName"]).ToUpper();
                string DOB = Convert.ToString(dt.Rows[0]["dob"]).ToUpper();
                string SEX = Convert.ToString(dt.Rows[0]["sex"]).ToUpper();
                string Race = Convert.ToString(dt.Rows[0]["race"]).ToUpper();

                DataTable dtMisc = ds.Tables["miscNoRec"];
                string MiscNumber = "";
                string MiscType = "";
                if (dtMisc.Rows.Count > 0)
                {
                    MiscNumber = Convert.ToString(dtMisc.Rows[0]["miscNo"]).ToUpper();
                    MiscType = Convert.ToString(dtMisc.Rows[0]["mnu_Type"]).ToUpper();
                }
                string PlaceOfBirth = Convert.ToString(dt.Rows[0]["pob"]).ToUpper();
                string SID = Convert.ToString(dt.Rows[0]["sidNo"]).ToUpper();
                string SSN = Convert.ToString(dt.Rows[0]["ssn"]).ToUpper();
                string Suffix = Convert.ToString(dt.Rows[0]["suffixName"]).ToUpper();
                string ori = Convert.ToString(dt.Rows[0]["ori"]).ToUpper();
                string ori_fingerprinting_agency = Convert.ToString(dt.Rows[0]["ori_fingerprinting_agency"]).ToUpper();

                reason = "";
                //BirthDate older than 10 years
                if (!validBirthDate(DOB))
                {
                    //Utilities.LogEvent("Inside validate Birthdate");
                    reason = "DOB not within acceptable limits";
                    return false;
                }

                bool ori_check = true;

                if (ori.Length != 9)
                {
                    reason += "ORI invalid format\n";
                    ori_check = false;
                }
                else if (ori.Substring(0, 2).ToUpper() != "KY")
                {
                    reason += "ORI invalid format\n";
                    ori_check = false;
                }

                if (ori_fingerprinting_agency.Length != 9)
                {
                    reason += "Fingerprinting ORI invalid format\n";
                    ori_check = false;
                }
                else if (ori_fingerprinting_agency.Substring(0, 2).ToUpper() != "KY")
                {
                    reason += "Fingerprinting ORI invalid format\n";
                    ori_check = false;
                }

                if (!ori_check)
                    return false;

                string SIDReason = "";

                int NameLength = Suffix.Length + LastName.Length + FirstName.Length + MiddleName.Length;
                if (NameLength > 28)
                {
                    reason += "\nName requires intervention. Longer than normal.";
                    return false;
                }

                if (validSID(SID, DOB, LastName, FirstName,
                    Race, SEX, SSN, out SIDReason))
                {
                    return true;
                }
                else
                {
                    reason = "Invalid SID: " + SIDReason;
                    Utilities.LogEvent("Arrest Rejected:" + reason);
                    return false;
                }
                //SidValidation
                //If Sid Exists
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                reason = "failed validation due to system error " + ex.Message;
                return false;
            }
        }

        private bool validSID(string SID, string DOB, string Last, string First,
            string Race, string SEX, string SSN, out string reason)
        {
            int numErrors = 0;

            try
            {
                Utilities.LogEvent("Inside valid SID");

                reason = "";
                //look up the sid first
                CData d = new CData(_database, true);

                string strSID = SID.Replace("KY", "");

                if (strSID.Length == 6)
                    strSID = "00" + strSID;

                string sql = "Select * from ExpungedLog Where SID = '" + strSID + "'";
                SqlDataReader dr = d.GetDataReader(sql);
                Utilities.LogEvent("Datareader for " + sql + " successfully built");
                //if there are any rows then this is an invalid sid.
                if (dr.HasRows)
                {
                    string RSN = Convert.ToString(dr["RSN"]);
                    reason += " SID has been " + RSN + ":" + strSID;
                    dr.Close();
                    return false;
                }
                dr.Close();

                sql = "Select MPINumber from CCHOffender where SID = '" + strSID + "'";
                dr = d.GetDataReader(sql);
                Utilities.LogEvent("Datareader for " + sql + " successfully built");
                //if there are no rows then this is a new sid and pass back control to calling process
                if (!dr.HasRows)
                {
                    Utilities.LogEvent("No rows for " + sql + " returing true");
                    dr.Close();
                    return true;
                }

                dr.Read();
                //get the MPI Number;
                int iMPI = Convert.ToInt32(dr[0]);

                dr.Close();
                //Removed per Robert Mortenson 10/29/2007
                //now look up the sex for match
                /*
                sql = "Select SEX from NameSEX where MPINumber = " + iMPI + " and PrimaryValueFlag = 'Y'";
                dr = d.GetDataReader(sql);
                if (!dr.HasRows)
                {
                dr.Close();
                //reason = "No Sex Record on File to match\n";
                //numErrors = 2;
                }
                else
                {
                //compare the values if different return false
                dr.Read();
                string compareSEX = Convert.ToString(dr[0]);
                Utilities.LogEvent("AFIS-SEX=" + compareSEX + " CCH-SEX=" + SEX);
                if (compareSEX.ToUpper() != SEX && SEX.TrimEnd().Length > 0 && compareSEX.TrimEnd().Length > 0)
                {
                reason += " Sex in arrest does not match CCH";
                numErrors = 2;
                }
                dr.Close();
                }
                //Hold if Two or more of the following do not match current records.
                //Name; SOC; DOB; Race
                //look up Social Security Number
                sql = "Select SOC from NameSOC where MPINumber = " + iMPI + " and PrimaryValueFlag = 'Y'";
                dr = d.GetDataReader(sql);
                if (!dr.HasRows)
                {
                dr.Close();
                //reason += "No SOC Record on File to match\n";
                //numErrors++;
                }
                else
                {
                //compare the values if different return false
                dr.Read();
                string compareSOC = Convert.ToString(dr[0]);
                Utilities.LogEvent("AFIS-SOC=" + compareSOC + " CCH-SOC=" + SSN);
                if (compareSOC.ToUpper() != SSN && SSN.TrimEnd().Length > 0 && compareSOC.TrimEnd().Length > 0)
                {
                reason += "SOC in arrest does not match CCH\n";
                numErrors++;
                }
                dr.Close();
                }
                //look up DOB
                sql = "Select DOB from NameDOB where MPINumber = " + iMPI + " and PrimaryValueFlag = 'Y'";
                dr = d.GetDataReader(sql);
                if (!dr.HasRows)
                {
                dr.Close();
                //reason = "No DOB Record on File to match\n";
                //return false;
                }
                else
                {
                //compare the values if different return false
                dr.Read();
                DateTime compareDOB = Convert.ToDateTime(dr[0]);
                DateTime ConvertedDOB = Utilities.getDatefromAfisString(DOB);
                Utilities.LogEvent("AFIS-DOB=" + compareDOB + " CCH-DOB=" + ConvertedDOB);
                if (DateTime.Compare(compareDOB, ConvertedDOB) != 0)
                {
                reason += "DOB in arrest does not match CCH\n";
                numErrors++;
                }
                dr.Close();
                }
                //look up Rac
                sql = "Select RAC from NameRAC where MPINumber = " + iMPI + " and PrimaryValueFlag = 'Y'";
                dr = d.GetDataReader(sql);
                if (!dr.HasRows)
                {
                dr.Close();
                //reason += "No RACE Record on File to match\n";
                //numErrors++;
                }
                else
                {
                //compare the values if different return false
                dr.Read();
                string compareRAC = Convert.ToString(dr[0]);
                if (compareRAC.ToUpper() != Race && Race.TrimEnd().Length > 0 && compareRAC.TrimEnd().Length > 0)
                {
                reason += "RACE in arrest does not match CCH\n";
                numErrors++;
                }
                dr.Close();
                }
                sql = "Select LastName, FirstName from NameIndex where MPINumber = " + iMPI;
                dr = d.GetDataReader(sql);
                if (!dr.HasRows)
                {
                dr.Close();
                //return true because there are not any there
                }
                else
                {
                //compare the values of all the names if different return false
                bool NameFound = false;
                while (dr.Read())
                {
                string compareName = Convert.ToString(dr[0]) + Convert.ToString(dr[1]);
                if (compareName.ToUpper() == Last + First)
                {
                NameFound = true;
                break;
                }
                }
                dr.Close();
                if (!NameFound)
                {
                reason += "Name in arrest does not match CCH\n";
                numErrors++;
                }
                }
                */
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);

                reason = "System Error: Contact Support " + ex.Message;
                return false;
            }

            Utilities.LogEvent("Error Count is " + Convert.ToString(numErrors));
            if (numErrors > 1)
                return false;
            else
                return true;
        }

        private bool validBirthDate(string strBDate)
        {
            //Utilities.LogEvent("Line 368 Successful BirthDate is " + strBDate);
            try
            {
                DateTime BirthDate = Utilities.getDatefromAfisString(strBDate);
                //Utilities.LogEvent("Line 372 Successful BirthDate is " + strBDate);
                //we add 10 years to the result date if its newer than 10 years ago fail it
                int iReturn = DateTime.Compare(BirthDate.AddYears(10), DateTime.Now);
                //Console.WriteLine("t1 > t2"); 
                //Utilities.LogEvent(Convert.ToString(iReturn) + " is compare return");

                if (iReturn > 0)
                    return false;
                else
                    return true;
            }
            catch (Exception ex)
            {
                //Utilities.LogEvent("validBirthDateError");
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
                return false;
            }
        }

        private void processSRE(string file_path)
        {
            try
            {
                //    CData _searchData = new CData(_database, true);
                CData _logData = this.SwitchDatabaseConnection;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);
            }
        }

        private string getNameQuery(int fields, string last, string first, string middle, string suffix, string dob)
        {
            //convert the date to something sql server will understand
            try
            {
                string dobQuery = "";
                try
                {
                    string year = dob.Substring(0, 4);
                    string month = dob.Substring(4, 2);
                    string day = dob.Substring(6, 2);

                    dobQuery = year + "-" + month + "-" + day;
                }
                catch
                {
                }//ignore this error it means the date was malformed

                string[] whereArray = new string[5];
                string sql = " Select Distinct Top 10  c.SID from NameIndex a " +
                             "Inner Join CCHOffender c on c.MPINumber = a.MPINumber " +
                             "Inner Join NameDOB e on e.MPINumber = a.MPINumber " +
                             "Where a.LastNameCode Like '" + last.TrimEnd() + "%' ";
                whereArray[0] = "";
                whereArray[1] = " and a.FirstNameCode Like '" + first.TrimEnd() + "%' ";
                whereArray[2] = " and e.DOB = '" + dobQuery + "' ";
                whereArray[3] = " and ISNULL(a.MiddleName,'') = '" + middle.TrimEnd() + "' ";
                whereArray[4] = " and ISNULL(OtherName,'') = '" + suffix + "' ";

                for (int i = 1; i < fields; i++)
                {
                    sql += whereArray[i];
                }

                return sql;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                return "";
            }
        }

        private string getNameQueryEx(int fields, string last, string first, string middle, string suffix, string dob, string last_name, string first_name, string nickGroup)
        {
            //convert the date to something sql server will understand
            try
            {
                string dobQuery = "";
                try
                {
                    string year = dob.Substring(0, 4);
                    string month = dob.Substring(4, 2);
                    string day = dob.Substring(6, 2);

                    dobQuery = year + "-" + month + "-" + day;
                }
                catch
                {
                }//ignore this error it means the date was malformed
                string[] sql = new string[7];

                sql[6] = " Select Distinct Top 10  c.SID from NameIndex a " +
                         "Inner Join CCHOffender c on c.MPINumber = a.MPINumber " +
                         "Inner Join NameDOB e on e.MPINumber = a.MPINumber " +
                         "Where a.LastNameCode = '" + last.TrimEnd().Replace("'", "''") + "'" +
                         " and (a.FirstNameCode = '" + first.TrimEnd().Replace("'", "''") + "' or a.FirstNameGroupNum  = " + nickGroup + " )" +
                         " and e.DOB = '" + dobQuery + "' ";

                sql[5] = " Select Distinct Top 10  c.SID from NameIndex a " +
                         "Inner Join CCHOffender c on c.MPINumber = a.MPINumber " +
                         "Where a.LastNameCode = '" + last.TrimEnd().Replace("'", "''") + "'" +
                         " and (a.FirstNameCode = '" + first.TrimEnd().Replace("'", "''") + "' or a.FirstNameGroupNum  = " + nickGroup + " )";
                sql[4] = " Select Distinct Top 10  c.SID from NameIndex a " +
                         "Inner Join CCHOffender c on c.MPINumber = a.MPINumber " +
                         "Inner Join NameDOB e on e.MPINumber = a.MPINumber " +
                         "Where a.LastNameCode Like '" + last.TrimEnd().Replace("'", "''") + "%'" +
                         " and (a.FirstNameCode = '" + first.TrimEnd().Replace("'", "''") + "' or a.FirstNameGroupNum = " + nickGroup + " )";
                //string get the NickName GroupNum for the FirstName

                sql[3] = " Select Distinct Top 10  c.SID from NameIndex a " +
                         "Inner Join CCHOffender c on c.MPINumber = a.MPINumber " +
                         "Inner Join NameDOB e on e.MPINumber = a.MPINumber " +
                         "Where a.LastNameCode Like '" + last.TrimEnd().Replace("'", "''") + "%'" +
                         " and a.FirstNameGroupNum  = " + nickGroup + " ";

                return sql[fields];
            }
            catch (Exception ex)
            {
                Utilities.LogError("Inside getNameQueryEx fields=" + Convert.ToString(fields) + " " +
                                   ex.Message);

                return "";
            }
        }
    }
}