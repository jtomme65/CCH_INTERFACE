using System;
using System.Collections.Generic;
using System.Linq;
using System.Configuration;
using System.Text;

namespace CCH_AFIS
{
    public static class ConfigHelper
    {
        private const string RunParseThreadKey = "RunParseThread";
        private const string RunCPIThreadKey = "RunCPIThread";
        private const string userKey = "user";
        private const string serverKey = "server";
        private const string passwordKey = "password";
        private const string storage_pathKey = "storage_path";
        private const string aoc_storage_pathKey = "aoc_storage";
        private const string kares_afis_inbound_pathKey = "kares_afis_inbound_path";
        private const string temp_pathKey = "temp_path";
        private const string cch_dbKey = "cch_db";
        private const string switch_dbKey = "switch_db";
        private const string jms_dbKey = "jms_db";
        private const string mailtoKey = "mailto";
        private const string mailfromKey = "mailfrom";
        private const string cch_identityKey = "cch_identity";
        private const string notify_emailKey = "notify_email";
        private const string aoc_urlKey = "aoc_url";
        private const string aoc_forward_storageKey = "aoc_forward_storage";
        private const string soundex_update_startKey = "soundex_update_start";
        private const string CPI_OUT_PATHKey = "CPI_OUT_PATH";
        private const string CPI_IN_PATHKey = "CPI_IN_PATH";
        private const string kares_service_passwordKey = "kares_service_password";
        private const string kares_service_userKey = "kares_service_user";
        private const string kares_rapsheet_retentionKey = "kares_rapsheet_retention";

        //2017 additions
        private const string ProcessAfisEmailMessagesKey = "ProcessAfisEmailMessages";
        private const string ProcessAfisQueueMessagesKey = "ProcessAfisQueueMessages";

        private const string AfisOutboundQueuePathKey = "AfisOutboundQueuePath";
        private const string AutoSendSuccessKey = "AutoSendSuccessMessages";


        public static bool AutoSendSuccess
        {
            get
            {
                if (ConfigurationManager.AppSettings[AutoSendSuccessKey] == null)
                    return false;
                else
                {
                    bool ret = false;
                    bool.TryParse(ConfigurationManager.AppSettings[AutoSendSuccessKey], out ret);
                    return ret;
                }
            }
        }

        public static string AfisOutboundQueuePath
        {
            get
            {
                return ConfigurationManager.AppSettings[AfisOutboundQueuePathKey];
            }
        }


        public static bool ProcessAfisEmailMessages
        {
            get
            {
                return SafeGetBoolConfig(ProcessAfisEmailMessagesKey,true);
            }
        }

        public static bool ProcessAfisQueueMessages
        {
            get
            {
                return SafeGetBoolConfig(ProcessAfisQueueMessagesKey, true);
            }
        }



        public static string RunParseThread
        {
            get
            {
                return ConfigurationManager.AppSettings[RunParseThreadKey];
            }
        }

        public static string RunCPIThread
        {
            get
            {
                return ConfigurationManager.AppSettings[RunCPIThreadKey];
            }
        }

        public static string user
        {
            get
            {
                return ConfigurationManager.AppSettings[userKey];
            }
        }

        public static string server
        {
            get
            {
                return ConfigurationManager.AppSettings[serverKey];
            }
        }

        public static string password
        {
            get
            {
                return ConfigurationManager.AppSettings[passwordKey];
            }
        }

        public static string storage_path
        {
            get
            {
                return ConfigurationManager.AppSettings[storage_pathKey];
            }
        }

        public static string aoc_storage_path
        {
            get
            {
                return ConfigurationManager.AppSettings[aoc_storage_pathKey];
            }
        }

        public static string kares_afis_inbound_path
        {
            get
            {
                return ConfigurationManager.AppSettings[kares_afis_inbound_pathKey];
            }
        }

        public static string temp_path
        {
            get
            {
                return ConfigurationManager.AppSettings[temp_pathKey];
            }
        }

        public static string cch_db
        {
            get
            {
                return ConfigurationManager.AppSettings[cch_dbKey];
            }
        }

        public static string switch_db
        {
            get
            {
                return ConfigurationManager.AppSettings[switch_dbKey];
            }
        }

        public static string jms_db
        {
            get
            {
                return ConfigurationManager.AppSettings[jms_dbKey];
            }
        }

        public static string mailto
        {
            get
            {
                return ConfigurationManager.AppSettings[mailtoKey];
            }
        }

        public static string mailfrom
        {
            get
            {
                return ConfigurationManager.AppSettings[mailfromKey];
            }
        }

        public static string cch_identity
        {
            get
            {
                return ConfigurationManager.AppSettings[cch_identityKey];
            }
        }

        public static string notify_email
        {
            get
            {
                return ConfigurationManager.AppSettings[notify_emailKey];
            }
        }

        public static string aoc_url
        {
            get
            {
                return ConfigurationManager.AppSettings[aoc_urlKey];
            }
        }

        public static string aoc_forward_storage
        {
            get
            {
                return ConfigurationManager.AppSettings[aoc_forward_storageKey];
            }
        }

        public static string soundex_update_start
        {
            get
            {
                return ConfigurationManager.AppSettings[soundex_update_startKey];
            }
        }

        public static string CPI_OUT_PATH
        {
            get
            {
                return ConfigurationManager.AppSettings[CPI_OUT_PATHKey];
            }
        }

        public static string CPI_IN_PATH
        {
            get
            {
                return ConfigurationManager.AppSettings[CPI_IN_PATHKey];
            }
        }

        public static string kares_service_password
        {
            get
            {
                return ConfigurationManager.AppSettings[kares_service_passwordKey];
            }
        }

        public static string kares_service_user
        {
            get
            {
                return ConfigurationManager.AppSettings[kares_service_userKey];
            }
        }

        public static int kares_rapsheet_retention
        {
            get
            {
                int retention = 30;
                int.TryParse(ConfigurationManager.AppSettings[kares_rapsheet_retentionKey],out retention);
                return retention;
            }
        }

        #region utility safe methods

        private static bool SafeGetBoolConfig(string key, bool defaultValue)
        {

            bool ret = defaultValue;
            if(ConfigurationManager.AppSettings.AllKeys.Contains(key))
            {
                bool.TryParse(ConfigurationManager.AppSettings[key], out ret);
            }

            return ret;

        }


        private static string SafeGetStringConfig(string key, string defaultValue)
        {

            string ret = defaultValue;
            if (ConfigurationManager.AppSettings.AllKeys.Contains(key))
            {
                ret = ConfigurationManager.AppSettings[key];
            }

            return ret;

        }
        #endregion

    }
}