using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace CCH_AFIS.CommunicationPackages
{
    public interface IAFISComm
    {
        void SendAfisData();

        string MessageType { get; set; }

        string MessageID { get; set; }

        bool Success { get; set; }

        string ErrorMessage { get; set; }

        XDocument Message { get; set; }


    }
}
