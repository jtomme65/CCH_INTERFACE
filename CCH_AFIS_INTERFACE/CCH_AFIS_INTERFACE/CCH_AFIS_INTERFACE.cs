using System;
using System.Configuration;
using System.Linq;
using System.ServiceProcess;
using System.Threading;
using CCH_AFIS;

namespace CCH_AFIS_INTERFACE
{
    public partial class CCH_AFIS_INTERFACE : ServiceBase
    {
       // private System.ComponentModel.Container components = null;

        private Thread _mailThread = null;
        private Thread _parseThread = null;
        private Thread _parseThread2 = null;

       // parseThreadWrapper pw = null;
       // parseThreadWrapper pwAOC = null;

        private Thread ReadServiceThread = null;

        private Thread ParseServiceThread = null;
        private Thread AOCParseServiceThread = null;
        private Thread ParseCPIInServiceThread = null;

        private string username = "";
        private string password = "";
        private string storagePath = "";
        private string aocstoragePath = "";
        private string tempStoragePath = "";
        private string POPServer = "";
        private string switch_db = "";
        private string cch_db = "";
        private string jms_db = "";
        private string mailto = "";
        private string mailfrom = "";
        private string cch_identity = "";
        private string notify_email = "";
        private string soundex_update_start = "1000000";
        private string aoc_forward_storage = "";
        private string aoc_url = "";
        private string CPIOutPath = string.Empty;
          private bool  stopReadThread  = false;
          private bool stopParseThread = false;
          private bool stopAOCParseThread = false;
          private string CPIInPath = string.Empty;
          private bool stopCPIInParseThread = false;

        public CCH_AFIS_INTERFACE()
        {
            InitializeComponent();
        }
      

        protected override void OnStart(string[] args)
        {

            ReadConfigFile();
            //ReadServiceThread = new Thread(ReadParser);
            //ReadServiceThread.Start();

            ParseServiceThread = new Thread(ParserQueue);
            ParseServiceThread.Start();

            AOCParseServiceThread = new Thread(AOCParserQueue);
            AOCParseServiceThread.Start();

            ParseCPIInServiceThread = new Thread(ParserCPIInQueue);
            ParseCPIInServiceThread.Start();


        }

        protected override void OnStop()
        {

            //stopReadThread = true;
            //ReadServiceThread.Join(TimeSpan.FromSeconds(5));
            //  if (ReadServiceThread.ThreadState & System.Threading.ThreadState.Running == System.Threading.ThreadState.Running)

            //  if ((ReadServiceThread.ThreadState && (System.Threading.ThreadState.Running == System.Threading.ThreadState.Running)))

            //{
            //if (ReadServiceThread != null)
            //{
            //    ReadServiceThread.Abort();
            //    ReadServiceThread.Join();
            //}
            // }

            stopParseThread = true;
            ParseServiceThread.Join(TimeSpan.FromSeconds(5));

            if (ParseServiceThread != null)
            {
                ParseServiceThread.Abort();
                ParseServiceThread.Join();
            }

            //stopAOCParseThread = true;
            //AOCParseServiceThread.Join(TimeSpan.FromSeconds(5));

            //if (AOCParseServiceThread != null)
            //{
            //    AOCParseServiceThread.Abort();
            //    AOCParseServiceThread.Join();
            //}


            // this is to stop the CPIIN queue
            stopCPIInParseThread = true;
            ParseCPIInServiceThread.Join(TimeSpan.FromSeconds(5));

            if (ParseCPIInServiceThread != null)
            {
                ParseCPIInServiceThread.Abort();
                ParseCPIInServiceThread.Join();
            }

        }

        private void ReadParser()
        {
            string tempPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string path = tempPath.Substring(0, tempPath.LastIndexOf(@"\"));
            int counter = 0;
            //   Utilities.LogEvent("Looking for DB Updates");
            while (!(stopReadThread))
            {
                counter += 1;

             //   Utilities.UpdateDatabases(path, switch_db, cch_db);
                readThreadWrapper rw = new readThreadWrapper(storagePath, username, password, POPServer, cch_identity, notify_email);
                rw.runProcess();
                rw = null;

            }
        }

        private void ParserQueue()
        {
            parseThreadWrapper pw = null;
            string tempPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string path = tempPath.Substring(0, tempPath.LastIndexOf(@"\"));		
             int counter = 0;
            //   Utilities.LogEvent("Looking for DB Updates");
             while (!(stopParseThread))
             {
                 counter += 1;
                 pw = new parseThreadWrapper(storagePath, switch_db, mailto, mailfrom, tempStoragePath , path, POPServer, cch_identity, aoc_forward_storage, aoc_url, jms_db, CPIOutPath);
                 pw.runProcess();
                 pw = null;

             }
        }

        private void ParserCPIInQueue()
        {
            CPIMessageQueue pw = null;
            string tempPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string path = tempPath.Substring(0, tempPath.LastIndexOf(@"\"));
            int counter = 0;
            //   Utilities.LogEvent("Looking for DB Updates");
            while (!(stopCPIInParseThread))
            {
                counter ++;
                pw = new CPIMessageQueue(this.CPIInPath, this.switch_db, this.mailto, this.mailfrom, this.tempStoragePath, path, this.POPServer, this.cch_identity, this.aoc_forward_storage, this.aoc_url, this.jms_db);
                pw.runProcess();
                pw = null;

            }
        }


        private void AOCParserQueue()
        {
            parseThreadWrapper pw = null;
            string tempPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string path = tempPath.Substring(0, tempPath.LastIndexOf(@"\"));
             int counter = 0;
            //   Utilities.LogEvent("Looking for DB Updates");
             while (!(stopAOCParseThread))
             {
                 counter += 1;
                 pw = new parseThreadWrapper(aocstoragePath, switch_db, mailto, mailfrom, tempStoragePath , path, POPServer, cch_identity, aoc_forward_storage, aoc_url, jms_db, CPIOutPath);
                 pw.runProcess();
                 pw = null;
             }
        }


        private void ReadConfigFile()

        {
            
            username = ConfigurationManager.AppSettings["user"].ToString();
            POPServer = ConfigurationManager.AppSettings["server"].ToString();
            password = ConfigurationManager.AppSettings["password"].ToString();
            storagePath = ConfigurationManager.AppSettings["storage_path"].ToString();
            aocstoragePath = ConfigurationManager.AppSettings["aoc_storage_path"].ToString();
            tempStoragePath = ConfigurationManager.AppSettings["temp_path"].ToString();
            cch_db = ConfigurationManager.AppSettings["cch_db"].ToString();
            jms_db = ConfigurationManager.AppSettings["jms_db"].ToString();
            switch_db = ConfigurationManager.AppSettings["switch_db"].ToString();
            mailto = ConfigurationManager.AppSettings["mailto"].ToString();
            mailfrom = ConfigurationManager.AppSettings["mailfrom"].ToString();
            cch_identity = ConfigurationManager.AppSettings["cch_identity"].ToString();
            notify_email = ConfigurationManager.AppSettings["notify_email"].ToString();
            aoc_url = ConfigurationManager.AppSettings["aoc_url"].ToString();
            aoc_forward_storage = ConfigurationManager.AppSettings["aoc_forward_storage"].ToString();
            soundex_update_start = ConfigurationManager.AppSettings["soundex_update_start"].ToString();
            CPIOutPath = ConfigurationManager.AppSettings["CPI_OUT_PATH"].ToString();
            CPIInPath = ConfigurationManager.AppSettings["CPI_IN_PATH"].ToString();

        }
    }
}


