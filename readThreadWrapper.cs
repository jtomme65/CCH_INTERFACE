using System;
using System.Collections;
using System.Linq;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;

namespace CCH_AFIS
{
    public class readThreadWrapper
    {

        private string _temp_path;
        private string _user;
        private string _password;
        private string _mail_server;
        private string _cch_identity;
        private string _notify_email;


        public readThreadWrapper(string temp_path, string user, string password, string mail_server, string cch_identity, string notify_email)
        {
            _temp_path = temp_path;
            _user = user;
            _password = password;
            _mail_server = mail_server;
            _cch_identity = cch_identity;
            _notify_email = notify_email;
            Utilities.LogEvent(" Read Thread Initilized with " + _temp_path + _user + _password + _mail_server);

        }


        public void Start()
        {

            //depreacated
            //ThreadStart ts = new ThreadStart(runProcess);
            //Thread t = new Thread(ts);
            //t.Priority = ThreadPriority.BelowNormal;
            //t.Start();

            //only for testing Soundex Accuracy
            /*
            ThreadStart ts2 = new ThreadStart(runCompare);
            Thread t2 = new Thread(ts2);
            t2.Priority = ThreadPriority.BelowNormal;
            t2.Start();
            */


        }














        public void runProcessEx()
        {
            bool secondMessage = false; ;
            bool messageSent = false;
            try
            {
                while (true)
                {
                    try
                    {

                        POP_MAIL_READER p = new POP_MAIL_READER();
                        p.Connect(_mail_server, _user, _password);
                        ArrayList IL = p.List();
                        foreach (Pop3Message msg in IL)
                        {
                            Pop3Message msg2 = p.Retrieve(msg);

                            System.Guid guid = System.Guid.NewGuid();
                            string newFile = _temp_path + @"/" + guid.ToString() + ".xml";
                            StreamWriter sw = new StreamWriter(newFile);
                            //check to see if there is binary data here
                            int iFind = msg2.message.IndexOf("<?xml");
                            if (iFind > 0)
                            {
                                Utilities.LogEvent("xml found");
                                //debug only to see what is coming from the message
                                //sw.Write(msg2.message);
                                //its in plain text
                                //sw.Write(msg2.message);
                                //its in plain text so we need to find the end of the message
                                //which will be </case-information>

                                string newString = msg2.message.Substring(iFind);
                                //now we need to decode this xml
                                newString = newString.Replace("=\r\n", "");
                                newString = newString.Replace("=3D", "=");

                                string testString = "</case-information>";
                                //testString = testString.Replace("\n", "");
                                int iFind2 = newString.IndexOf(testString, 0);

                                //this is a new string so iFInd may not be greater than iFind2 but iFind 
                                iFind = 0; //new location of beginning of xml string
                                Utilities.LogEvent(Convert.ToString(iFind2) + " is find index on case information");
                                Utilities.LogEvent(Convert.ToString(iFind) + " is find index on brginning");
                                if (iFind2 > 0)
                                {
                                    //we have an xml file in plain text we are looking for


                                    newString = newString.Substring(0, iFind2 + testString.Length);
                                    Utilities.LogEvent(newString);
                                    sw.Write(newString);
                                    //if there is no valid xml we write an error into the file
                                    //audit the receipt of this transaction
                                    Utilities.LogEvent("Message Received:" + newString);

                                }
                                else
                                {
                                    Utilities.LogError("XML Error: \n" + newString);
                                    sw.Close();

                                    //sw.WriteLine("INVALID ATTACHMENT");
                                    //Utilities.AuditEvent("Message Received:" + newString,true);                                    

                                }


                            }
                            else
                            {
                                //its binary and we need to convert it
                                try
                                {
                                    iFind = msg2.message.ToLower().IndexOf("filename=");
                                    string newString = msg2.message.Substring(iFind);
                                    if (iFind > 0)
                                    {
                                        //we have a binary attachment
                                        iFind = newString.ToLower().IndexOf(".xml");
                                        newString = newString.Substring(iFind + 4).Trim();
                                        //now we need to decode this xml
                                        string outString = Utilities.base64Decode(newString);
                                        sw.Write(outString);

                                    }
                                }
                                catch (Exception innerEX)
                                {
                                    Utilities.LogError(innerEX.Message);

                                }
                            }

                            sw.Close();
                            p.Delete(msg2);
                        }
                        p.Disconnect();
                        //wait ten seconds before we talk to the email server again
                        if (messageSent)
                        {

                            Utilities.sendEmail(@"e:\Applications\CCH_RESTART_INSTRUCTIONS.txt", _notify_email, "errors@mail.staging", "ERROR Resolved CCH INTERFACE RESUMED", System.Guid.NewGuid().ToString(), _mail_server);

                        }
                        messageSent = false;
                        secondMessage = false;
                        Thread.Sleep(1000);
                    }
                    catch (Exception ex)
                    {

                        if (!messageSent)
                        {
                            if (secondMessage)
                            {
                                Utilities.LogError("POP Service Failure:" + ex.Message);
                                Utilities.sendEmail(@"e:\Applications\CCH_RESTART_INSTRUCTIONS.txt", _notify_email, "errors@mail.staging", "ERROR", System.Guid.NewGuid().ToString(), _mail_server);
                                messageSent = true;
                            }
                            else
                            {
                                // we will pause for 10 seconds to see if the message will clear
                                Thread.Sleep(10000);
                                secondMessage = true;
                            }
                        }
                        //break;
                    }

                }
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);

            }

        }


        public void runProcess()
        {
            bool secondMessage = false; ;
            bool messageSent = false;
            try
            {
                while (true)
                {
                    try
                    {

                        POP_MAIL_READER p = new POP_MAIL_READER();
                        p.Connect(_mail_server, _user, _password);
                        ArrayList IL = p.List();
                        foreach (Pop3Message msg in IL)
                        {
                            Pop3Message msg2 = p.Retrieve(msg);

                            System.Guid guid = System.Guid.NewGuid();
                            string newFile = _temp_path + @"/" + guid.ToString() + ".xml";
                            StringWriter sw = new StringWriter();
                            //check to see if there is binary data here
                            int iFind = msg2.message.IndexOf("<?xml");
                            if (iFind > 0)
                            {
                                Utilities.LogEvent("xml found");
                                
                                string newString = msg2.message.Substring(iFind);
                                //now we need to decode this xml
                                newString = newString.Replace("=\r\n", "");
                                newString = newString.Replace("=3D", "=");

                                string testString = "</case-information>";
                                //testString = testString.Replace("\n", "");
                                int iFind2 = newString.IndexOf(testString, 0);

                                //this is a new string so iFInd may not be greater than iFind2 but iFind 
                                iFind = 0; //new location of beginning of xml string
                                Utilities.LogEvent(Convert.ToString(iFind2) + " is find index on case information");
                                Utilities.LogEvent(Convert.ToString(iFind) + " is find index on brginning");
                                if (iFind2 > 0)
                                {
                                    //we have an xml file in plain text we are looking for


                                    newString = newString.Substring(0, iFind2 + testString.Length);
                                    Utilities.LogEvent(newString);
                                    sw.Write(newString);
                                    //if there is no valid xml we write an error into the file
                                    //audit the receipt of this transaction
                                    Utilities.LogEvent("Message Received:" + newString);

                                }
                                else
                                {
                                    Utilities.LogError("XML Error: \n" + newString);
                                    //sw.Close();

                                    //sw.WriteLine("INVALID ATTACHMENT");
                                    //Utilities.AuditEvent("Message Received:" + newString,true);                                    

                                }


                            }
                            else
                            {
                                //its binary and we need to convert it
                                try
                                {
                                    iFind = msg2.message.ToLower().IndexOf("filename=");
                                    string newString = msg2.message.Substring(iFind);
                                    if (iFind > 0)
                                    {
                                        //we have a binary attachment
                                        iFind = newString.ToLower().IndexOf(".xml");
                                        newString = newString.Substring(iFind + 4).Trim();
                                        //now we need to decode this xml
                                        string outString = Utilities.base64Decode(newString);
                                        sw.Write(outString);

                                    }
                                }
                                catch (Exception innerEX)
                                {
                                    Utilities.LogError(innerEX.Message);

                                }
                            }
                            File.WriteAllText(newFile, sw.ToString());
                            sw.Close();
                            p.Delete(msg2);
                        }
                        p.Disconnect();
                        //wait ten seconds before we talk to the email server again
                        if (messageSent)
                        {

                            Utilities.sendEmail(@"e:\Applications\CCH_RESTART_INSTRUCTIONS.txt", _notify_email, "errors@mail.staging", "ERROR Resolved CCH INTERFACE RESUMED", System.Guid.NewGuid().ToString(), _mail_server);

                        }
                        messageSent = false;
                        secondMessage = false;
                        Thread.Sleep(1000);
                    }
                    catch (Exception ex)
                    {

                        if (!messageSent)
                        {
                            if (secondMessage)
                            {
                                Utilities.LogError("POP Service Failure:" + ex.Message);
                                Utilities.sendEmail(@"e:\Applications\CCH_RESTART_INSTRUCTIONS.txt", _notify_email, "errors@mail.staging", "ERROR", System.Guid.NewGuid().ToString(), _mail_server);
                                messageSent = true;
                            }
                            else
                            {
                                // we will pause for 10 seconds to see if the message will clear
                                Thread.Sleep(10000);
                                secondMessage = true;
                            }
                        }
                        //break;
                    }

                }
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);

            }

        }

        public static void runTestnProcessReadDrop()
        {
            bool secondMessage = false; ;
            bool messageSent = false;
            try
            {
                while (true)
                {
                    try
                    {

                        string[] files = Directory.GetFiles(@"C:\inetpub\mailroot\Drop", "*.EML");

                        List<string> IL = files.ToList();
                        foreach (string msg in IL)
                        {

                            string msg2 = File.ReadAllText(msg);
                            System.Guid guid = System.Guid.NewGuid();
                           // string newFile = _temp_path + @"/" + guid.ToString() + ".xml";
                            StringWriter sw = new StringWriter();
                            //check to see if there is binary data here
                            int iFind = msg2.IndexOf("<?xml");
                            if (iFind > 0)
                            {
                                Utilities.LogEvent("xml found");

                                string newString = msg2.Substring(iFind);
                                //now we need to decode this xml
                                newString = newString.Replace("=\r\n", "");
                                newString = newString.Replace("=3D", "=");

                                string testString = "</case-information>";
                                //testString = testString.Replace("\n", "");
                                int iFind2 = newString.IndexOf(testString, 0);

                                //this is a new string so iFInd may not be greater than iFind2 but iFind 
                                iFind = 0; //new location of beginning of xml string
                                Utilities.LogEvent(Convert.ToString(iFind2) + " is find index on case information");
                                Utilities.LogEvent(Convert.ToString(iFind) + " is find index on brginning");
                                if (iFind2 > 0)
                                {
                                    //we have an xml file in plain text we are looking for


                                    newString = newString.Substring(0, iFind2 + testString.Length);
                                    Utilities.LogEvent(newString);
                                    sw.Write(newString);
                                    //if there is no valid xml we write an error into the file
                                    //audit the receipt of this transaction
                                    Utilities.LogEvent("Message Received:" + newString);

                                }
                                else
                                {
                                    Utilities.LogError("XML Error: \n" + newString);
                                    //sw.Close();

                                    //sw.WriteLine("INVALID ATTACHMENT");
                                    //Utilities.AuditEvent("Message Received:" + newString,true);                                    

                                }
                                Utilities.DeleteFile(msg);

                            }
                            else
                            {
                                //its binary and we need to convert it
                                try
                                {
                                    iFind = msg2.ToLower().IndexOf("filename=");
                                    string newString = msg2.Substring(iFind);
                                    if (iFind > 0)
                                    {
                                        //we have a binary attachment
                                        iFind = newString.ToLower().IndexOf(".xml");
                                        newString = newString.Substring(iFind + 4).TrimStart().TrimEnd();

                                        iFind = newString.ToLower().IndexOf("=");
                                        newString = newString.Substring(0,iFind).TrimStart().TrimEnd();
                                        while (!newString.EndsWith("=="))
                                        {
                                            newString += "=";
                                        }
                                        //now we need to decode this xml
                                        string outString = Utilities.base64Decode(newString);
                                        sw.Write(outString);
                                        
                                    }
                                }
                                catch (Exception innerEX)
                                {
                                    Utilities.LogError(innerEX.Message);

                                }
                            }
                            //File.WriteAllText(newFile, sw.ToString());
                            string outText = sw.ToString();
                            Console.WriteLine(outText);
                            sw.Close();
                            
                            messageSent = true;
                            
                        }
                        //p.Disconnect();
                        //wait ten seconds before we talk to the email server again
                        if (messageSent)
                        {

                            //Utilities.sendEmail(@"e:\Applications\CCH_RESTART_INSTRUCTIONS.txt", _notify_email, "errors@mail.staging", "ERROR Resolved CCH INTERFACE RESUMED", System.Guid.NewGuid().ToString(), _mail_server);

                        }
                        messageSent = false;
                        secondMessage = false;
                        Thread.Sleep(1000);
                    }
                    catch (Exception ex)
                    {

                        Console.WriteLine(ex.Message);
                    }

                }
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                Utilities.LogError(ex.StackTrace);

            }

        }

    }
}
