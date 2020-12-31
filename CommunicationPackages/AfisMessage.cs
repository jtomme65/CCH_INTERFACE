using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace CCH_AFIS.CommunicationPackages
{
    public abstract class AfisMessage : IAFISComm
    {
        public abstract void SendAfisData();

        public string MessageType { get; set; }

        public string MessageID { get; set; }

        public string TCN { get; set; }

        public XDocument Message { get; set; }

        public bool Success { get;  set; }

        public string ErrorMessage { get;  set; }
    }
}
