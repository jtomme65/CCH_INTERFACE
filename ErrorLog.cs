using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Reflection;
using System.Globalization;

namespace CCH_AFIS
{
    /// <summary>
    /// Summary description for ErrorLog.
    /// </summary>
    public class ErrorLog
    {
        public ErrorLog()
        {

        }

        public static void write(string text)
        {

            string dateString = DateTime.Now.ToString("yyyyMMdd", DateTimeFormatInfo.InvariantInfo);
            string timeString = DateTime.Now.ToString("yyyy:MM:dd:hh:mm:ss", DateTimeFormatInfo.InvariantInfo);
            string tempPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string path = tempPath.Substring(0, tempPath.LastIndexOf(@"\"));
            string filePath = path + @"\CCH_AFISLog" + dateString + ".log";
            StreamWriter sw = new StreamWriter(filePath, true);
            //sw.WriteLine(DateTime.Now.ToLongTimeString() + ":");
            sw.WriteLine(timeString);
            sw.WriteLine("\t\t" + text);
            sw.Close();

        }

        public static void writeException(Exception ex)
        {
            write(ex.Message + Environment.NewLine + ex.StackTrace);
            if (ex.InnerException != null)
            {
                write("Inner Exception " + ex.InnerException.Message + Environment.NewLine + ex.InnerException.StackTrace);

            }

        }
    }
}
