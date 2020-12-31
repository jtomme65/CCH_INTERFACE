using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CCH_AFIS.Managers
{
    public static class TemplateManager
    {

        #region plublic methods

        public static string GetTeplateByType(bool success, string TransactionType)
        {
            if (success)
            {

                return GetGenericSuccessTemplateByType(TransactionType);
            }
            else
            {
                return GetGenericErrorTemplateByType(TransactionType);

            }
        }

        #endregion

        #region constants
        private const string TransactionTypeReplacement = "[TOT]";
        private const string APPDSKey = "APPDS";
        private const string SRESKey = "SRES";
        private const string ERRTSKey = "ERRTS";
        private const string KSRESKey = "KSRES";

        public const string GenericSuccess = @"<?xml version=""1.0"" encoding=""UTF-8"" ?>
        <case-information version=""1.0"">
        <header>
                <type-of-trans>[TOT]</type-of-trans>
                <date>[DATE]</date>
                <dest-agency>OMNITRAK</dest-agency>
                <orig-agency>CCH-SYSTEM</orig-agency>
                <tcn>[TCN]</tcn>
                <tcr>[TCR]</tcr>
                <case-id>[CASEID]</case-id>
                <priority>4</priority>
                <user>CCH_AFIS_INTERFACE</user>
                <host>[HOST]</host>
                <application>CCH</application>
        </header>
</case-information>";

        public const string GenericError = @"<?xml version=""1.0"" encoding=""UTF-8"" ?>
        <case-information version=""1.0"">
        <header>
                <type-of-trans>TOT</type-of-trans>
                <date>[DATE]</date>
                <dest-agency>OMNITRAK</dest-agency>
                <orig-agency>CCH-SYSTEM</orig-agency>
                <tcn>[TCN]</tcn>
                <tcr>[TCR]</tcr>
                <case-id>[CASEID]</case-id>
                <priority>4</priority>
                <user>CCH_AFIS_INTERFACE</user>
                <host>[HOST]</host>
                <application>CCH</application>
        </header>
        <descriptor-data>
                <cchErrorMessage>System Error</cchErrorMessage>
        </descriptor-data>
</case-information>";

        private const string SRCEKey = "SRCE";
        private const string ADDEKey = "ADDE";
        private const string SREEKey = "SREE";
        private const string ERRTEKey = "ERRTE";
        private const string APPDEKey = "APPDE";
        private const string KSREEKey = "KSREE";

        #endregion

        //SRES, ERRTS, APPDS, KSRES 
        #region success properties
        public static string SRES
        {
            get { return GetGenericSuccessTemplateByType(SRESKey); }
        }

        public static string ERRTS
        {
            get { return GetGenericSuccessTemplateByType(ERRTSKey); }
        }

        public static string KSRES
        {
            get { return GetGenericSuccessTemplateByType(KSRESKey); }
        }
        public static string APPDS
        {
            get { return GetGenericSuccessTemplateByType(APPDSKey); }            
        }

        
        //SRES, ERRTS, APPDS, KSRES 

       

        private static string GetGenericSuccessTemplateByType(string t)
        {
            return GenericSuccess.Replace(TransactionTypeReplacement, t);
        }

        #endregion

        //SRCE, ADDE, SREE, ERRTE, APPDE, KSREE
        #region error properties

        public static string ADDE
        {
            get { return GetGenericErrorTemplateByType(SREEKey); }
        }

        public static string SRCE
        {
            get { return GetGenericErrorTemplateByType(SRCEKey); }
        }

        public static string SREE
        {
            get { return GetGenericErrorTemplateByType(SREEKey); }
        }

        public static string ERRTE
        {
            get { return GetGenericErrorTemplateByType(ERRTEKey); }
        }

        public static string KSREE
        {
            get { return GetGenericErrorTemplateByType(KSREEKey); }
        }
        public static string APPDE
        {
            get { return GetGenericErrorTemplateByType(APPDEKey); }
        }


        //SRES, ERRTS, APPDS, KSRES 



        private static string GetGenericErrorTemplateByType(string t)
        {
            return GenericError.Replace(TransactionTypeReplacement, t);
        }

        #endregion
    }
}
