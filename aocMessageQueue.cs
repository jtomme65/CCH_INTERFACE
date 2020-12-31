using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace CCH_AFIS
{
    class aocMessageQueue
    {
        private string _path = "";
        private string _url = "";

        public aocMessageQueue(string path, string url)
        {
            _path = path;
            _url = url;
        }



        public void Start()
        {

            ThreadStart ts = new ThreadStart(runProcess);
            Thread t = new Thread(ts);
            t.Priority = ThreadPriority.BelowNormal;
            t.Start();

        }


        private void runProcess()
        {


            while (true)
            {

                try
                {
                    Utilities.LogEvent("Inside aocMessageQueue path=" + _path + " url=" + _url);
                    if (!Utilities.sendAOCArrests(_path, _url))
                    {
                        //problem with AOC Connectivity wait 10 Seconds
                        Utilities.AuditEvent("Pausing AOC Feed for 10 Seconds", false);
                        Thread.Sleep(10000);
                    }

                }
                catch (Exception ex)
                {
                    Utilities.LogError(ex.Message);
                    Utilities.LogError(ex.StackTrace);
                    Utilities.LogError("Pausing AOC Feed for 90 Seconds");
                    Thread.Sleep(90000);

                }
            }

        }







    }
}
