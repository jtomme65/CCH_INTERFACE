using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace TestDataGeneration
{
    class Program
    {
        static void Main(string[] args)
        {
            DateTime startDate = DateTime.Now.AddDays(-4);
            
            CCH_SWITCHEntities ctx = new CCH_SWITCHEntities();
            //GenerateAddsMessages(ctx, startDate);

            //generate HAZMAT sample messages
            //GenerateHazMatMessages(ctx, startDate.AddDays(-365));
            //GenerateBulkMessages(ctx,startDate);
            GenerateFailedKaresMessages(ctx,startDate);
            //generate SRE sample messages
            //GenerateMessages(ctx, startDate,"SRE");
            //GenerateMessages(ctx, startDate, "APPD");
        }
  
        private static void GenerateHazMatMessages(CCH_SWITCHEntities ctx, DateTime startDate)
        {
            //generate HAZMAT sample messages
            var z = from c in ctx.AFIS_TRANSACTIONS
                    where c.TRANS_DATE > startDate &&
                          c.TRANS_TEXT.Contains("HAZ000Z") &&
                          c.TRANS_TEXT.Contains("<errorMessage") == false &&
                          c.TRANS_TYPE != "SRE"
                    select c;
            int i = 0;
            foreach (var o in z)
            {
                string val = o.TRANS_TEXT;

                WriteTestRecord(val,false,@"C:\dev\afis_inbound\");
                
                i++;
                if (i > 10)
                    break;
            }
            
        }

        private static void GenerateBulkMessages(CCH_SWITCHEntities ctx, DateTime startDate)
        {
            //generate HAZMAT sample messages
            var z = (from c in ctx.AFIS_TRANSACTIONS
                    where c.TRANS_DATE > startDate
                    select c).Take(500);
            int i = 0;
            foreach (var o in z)
            {
                string val = o.TRANS_TEXT;

                WriteTestRecord(val, true, @"C:\Dev\afis_inbound\");

                i++;
                if (i > 500)
                    break;
            }

        }

        private static void WriteTestRecord(string val, bool fake, string path)
        {


            string[] ignores = new string[] {"type-of-trans","date","application","LogicalRecordLength","TypeOfTransaction"};
            List<string> ignoreElements = ignores.ToList();


            XDocument doc = XDocument.Parse(val);
            if(fake)
            {
                foreach (var element in doc.Descendants())
                {
                    if (!element.HasElements && ignoreElements.Contains(element.Name.ToString()) == false)
                    {
                        element.Value = Guid.NewGuid().ToString();
                    }
                }
            }
            doc.Save(path + "\\" + Guid.NewGuid().ToString() + ".xml");

            
        }
  
        private static void GenerateMessages(CCH_SWITCHEntities ctx, DateTime startDate, string typ)
        {
            //generate SRE sample messages
            var z2 = from c in ctx.AFIS_TRANSACTIONS
                     where c.TRANS_DATE > startDate &&
                           c.TRANS_TYPE == typ
                     select c;
            int i = 0;
            foreach (var o in z2)
            {
                string val = o.TRANS_TEXT;
                  
                File.WriteAllText(@"C:\dev\afis_inbound\" + Guid.NewGuid().ToString() + ".xml", val);
                  
                i++;
                if (i > 100)
                    break;
            }
            
        }

        private static void GenerateKSREMessages(CCH_SWITCHEntities ctx, DateTime startDate)
        {
            //generate SRE sample messages
            var z2 = from c in ctx.AFIS_TRANSACTIONS
                     where c.TRANS_DATE > startDate &&
                           c.TRANS_TYPE == "KSRE"
                     select c;
            int i = 0;
            foreach (var o in z2)
            {
                string val = o.TRANS_TEXT;

                File.WriteAllText(@"C:\dev\afis_inbound\" + Guid.NewGuid().ToString() + ".xml", val);

                i++;
                if (i > 100)
                    break;
            }

        }
  
        private static void GenerateAddsMessages(CCH_SWITCHEntities ctx, DateTime startDate)
        {
            var q = from c in ctx.tbAuditTrailBackups
                    //where c.fdAuditTrailMessage.StartsWith("File Returned:")
                    where c.fdAuditTrailDate > startDate
                    select c;
            int i = 0;
            foreach (var o in q)
            {
                int loc = o.fdAuditTrailMessage.IndexOf("<");
                if (loc > -1)
                {
                    string val = o.fdAuditTrailMessage.Substring(loc);
                    if (val.Contains("dnaOnFIle") || val.Contains("ADDS"))
                    {
                        File.WriteAllText(@"C:\dev\cpi_inbound\" + Guid.NewGuid().ToString() + ".xml", val);
                    }
                      
                    i++;
                    if (i > 10)             
                        break;
                }
            }
            
        }

        private static void GenerateFailedKaresMessages(CCH_SWITCHEntities ctx, DateTime startDate)
        {
            string[] failed = new string[]{"15531792"};
            List<string> flist = failed.ToList();
            var q = from c in ctx.AFIS_TRANSACTIONS
                    //where c.fdAuditTrailMessage.StartsWith("File Returned:")
                    where c.TRANS_DATE > startDate
                    && c.TRANS_TYPE == "APPD"
                    && c.TRANS_TEXT.Contains("<tcn>1553")
                    select c;
            int i = 0;
            foreach (var o in q)
            {
                foreach(var s in flist)
                {
                    if (o.TRANS_TEXT.Contains(s))
                    {
                        File.WriteAllText(@"C:\dev\afis_inbound\" + Guid.NewGuid().ToString() + ".xml", o.TRANS_TEXT);
                        if (i > 25)
                            break;
                    }
                    
                }
            }

        }
    }
}
