using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CCH_AFIS;
using System.Configuration;
using System.Threading;

namespace TEST_CCHAFISCONSOLE
{
    class Program
    {

        private const string RunParseThreadKey = "RunParseThread";
        private const string RunCPIThreadKey = "RunCPIThread";
        private const string storage_path_key = "storage_path";
        private const string switch_db_key = "switch_db";
        private const string CPI_OUT_PATH_KEY = "CPI_OUT_PATH";
        private const string CPI_IN_PATH_KEY = "CPI_IN_PATH";

        private static string username = "";
        private static string password = "";
        private static string storagePath = "";
        private static string aocstoragePath = "";
        private static string tempStoragePath = "";
        private static string POPServer = "";
        private static string switch_db = "";
        private static string cch_db = "";
        private static string jms_db = "";
        private static string mailto = "";
        private static string mailfrom = "";
        private static string cch_identity = "";
        private static string notify_email = "";
        private static string soundex_update_start = "1000000";
        private static string aoc_forward_storage = "";
        private static string aoc_url = "";
        private static string CPIOutPath = string.Empty;
        private static bool stopReadThread = false;
        private static bool stopParseThread = false;
        private static bool stopAOCParseThread = false;
        private static string CPIInPath = string.Empty;
        private static bool stopCPIInParseThread = false;


        private static void ReadConfigFile()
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

        static void Main(string[] args)
        {

            ReadConfigFile();

            Thread ParseThread = null;
            Thread CPIThread = null;
            if (args.Length > 0 && args[0] == "READTEST")
            {
                readThreadWrapper.runTestnProcessReadDrop();

            }
            else
            {
                if (bool.Parse(GetConfig(RunParseThreadKey)))
                {
                    ThreadStart ts = new ThreadStart(RunParseThread);
                    ParseThread = new Thread(ts);
                    ParseThread.Start();
                }

                if (bool.Parse(GetConfig(RunCPIThreadKey)))
                {
                    ThreadStart ts = new ThreadStart(RunCPIThread);
                    CPIThread = new Thread(ts);
                    CPIThread.Start();

                }
                //if (ParseThread != null || CPIThread != null)
                //{
                //    Console.ReadLine();
                //    if (ParseThread != null)
                //        ParseThread.Abort();
                //    if (CPIThread != null)
                //        CPIThread.Abort();
                //}
            }

        }
  
        private static void RunCPIThread()
        {
            string tempPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string path = tempPath.Substring(0, tempPath.LastIndexOf(@"\"));
            CPIMessageQueue cpi = new CPIMessageQueue(CPIInPath, switch_db, mailto, mailfrom, tempStoragePath, path, POPServer, cch_identity, aoc_forward_storage, aoc_url, jms_db);
                                 //new CPIMessageQueue(cpi_inbound_path, conn, "","",@"C:\XML Files\Destination", @"C:\", "192.168.55.6", "System", "", "", "");

            cpi.runProcess();
        }
  
        private static void RunParseThread()
        {
            string storage_path = GetConfig(storage_path_key);
            string conn = GetConfig(switch_db_key);
            string cpi_out = GetConfig(CPI_OUT_PATH_KEY);
            parseThreadWrapper p = new parseThreadWrapper(storage_path, conn,
                "", "", "", "", "", "", "", "", "", cpi_out);
            p.runProcess();
        }

        private static string GetConfig(string key)
        {
            try
            {
                string ret = null;
                ret =  System.Configuration.ConfigurationManager.AppSettings[key];
                return ret;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Missing Config Value", key);
                throw ex;
            }

        }

    }
}
