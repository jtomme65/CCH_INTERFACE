using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CCH_AFIS.CommunicationPackages
{
    public class AFISEmailMessage : AfisMessage
    {

        public bool IsBinary { get; set; }
        public string Recipients { get; set; }
        public string Sender { get; set; }
        public string SmtpServer { get; set; }
        public string EmailAddress { get; set; }
        public MemoryStream FileMemoryStream { get; set; }
        public string AttachmentPath { get; set; }


        public override void SendAfisData()
        {
            if (this.IsBinary)
                Utilities.sendEmail(this.FileMemoryStream, this.Recipients, this.Sender, this.MessageType, this.MessageID, this.SmtpServer);
            else
                Utilities.sendEmail(this.AttachmentPath, this.Recipients, this.Sender, this.MessageType, this.MessageID, this.SmtpServer);

            
        }
    }
}
