using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace CCH_AFIS.CommunicationPackages
{
    public class AFISQueueMessage : AfisMessage
    {


        public string PersistancePath { get; set; }
        public string AttachmentPath { get; set; }

        private string FullMessagePath
        {

            get { return PersistancePath + "\\" + MessageID +"-" + DateTime.Now.ToString("yyyyMMddhhmmss") + ".xml"; }
        }

        public override void SendAfisData()
        {
            try
            {
                Utilities.QueueSFTP(this.Message, this.MessageType, this.MessageID, this.FullMessagePath);
                this.Success = true;
            
            }
            catch(Exception ex)
            {
                this.Success = false;
            }
        }


        public static IAFISComm CreateAndSendAfisData(string persistancePath,string  messageType,string messageID,XDocument message)
        {
                    AFISQueueMessage m = new AFISQueueMessage();
                    m.PersistancePath = persistancePath;
                    m.MessageType = messageType;
                    m.Message = message;
                    m.MessageID = messageID;

                    m.SendAfisData();

                    return m;

        }
    }
}
