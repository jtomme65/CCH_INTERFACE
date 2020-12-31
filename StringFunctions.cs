using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CCH_AFIS
{
    class StringFunctions
    {
        public static string vReplaceTrailing(string target, string rstrFromString, string rstrToString)
        {
            try
            {
                int targetlength = target.Length;
                int fromLength = rstrFromString.Length;
                if (targetlength == 0 || fromLength > targetlength)
                    return target;

                int startPos = targetlength - fromLength;

                string checkString = target.Substring(startPos);
                string baseString = target.Substring(0, startPos);

                checkString = checkString.Replace(rstrFromString, rstrToString);
                string retString = baseString + checkString;
                return retString;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                return target;


            }
        }



        public static string vReplaceLeading(string target, string rstrFromString, string rstrToString)
        {
            try
            {
                int targetLength = target.Length;
                int fromLength = rstrFromString.Length;
                if (targetLength == 0 || fromLength > targetLength)
                    return target;

                int startPos = 0;

                string checkString = target.Substring(startPos, fromLength);
                string baseString = target.Substring(fromLength, targetLength - fromLength);

                checkString = checkString.Replace(rstrFromString, rstrToString);
                string retString = checkString + baseString;
                return retString;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                return target;


            }
        }


        bool bValidReplacementStrings(int nFromLen, int nToLen, int nNameLen)
        {
            // If looking for string bigger than length
            // of name or substituting a string bigger
            // than the string looking for, then 
            // return false.

            if (nFromLen > nNameLen || nFromLen < nToLen)
                return false;
            return true;
        }



        public static string GetSoundex(string strName, bool nFirstNameFlag, bool ReplaceNickName)
        {
            if (strName.Length == 0)
            {
                return "";
            }

            string strCode = strName;

            if (nFirstNameFlag)
            {
                // Replace trailing IE and I with Y in first name.
                strCode = vReplaceTrailing(strCode, "IE", "Y");
                strCode = vReplaceTrailing(strCode, "I", "Y");

                // Replace first name nicknames by "full" name
                // depending on whether input parameter flag set.
                if (ReplaceNickName)
                    strCode = TranslateNickName(strCode);
                //not needed for Kentucky
            }

            // Replace leading characters.

            strCode = vReplaceLeading(strCode, "BY", "BI");
            strCode = vReplaceLeading(strCode, "KN", "N ");
            strCode = vReplaceLeading(strCode, "MAC", "MC");
            strCode = vReplaceLeading(strCode, "PF", "F");
            strCode = vReplaceLeading(strCode, "PH", "F");
            strCode = vReplaceLeading(strCode, "SCH", "S");

            // Translate leading K (not followed by N) to C.
            strCode = vReplaceLeadingK(strCode);

            // Replace trailing characters.
            strCode = vReplaceTrailing(strCode, "DT", "D");
            strCode = vReplaceTrailing(strCode, "EE", "Y");
            strCode = vReplaceTrailing(strCode, "IE", "Y");

            // Special rule for first names only.
            if (nFirstNameFlag)
                strCode = vReplaceTrailing(strCode, "I", "Y");

            // Replace trailing characters.
            strCode = vReplaceTrailing(strCode, "ND", "D");
            strCode = vReplaceTrailing(strCode, "NT", "D");
            strCode = vReplaceTrailing(strCode, "RD", "D");
            strCode = vReplaceTrailing(strCode, "RT", "D");

            // Replace non-leading characters.

            //get the first char
            string FirstChar = strCode.Substring(0, 1);
            strCode = strCode.Substring(1);



            strCode = strCode.Replace("EV", "AF");
            strCode = strCode.Replace("E", "A");
            strCode = strCode.Replace("I", "A");
            strCode = strCode.Replace("O", "A");
            strCode = strCode.Replace("U", "A");
            strCode = strCode.Replace("Q", "G");
            strCode = strCode.Replace("Z", "S");

            // Special rule for last names only.
            if (!nFirstNameFlag)
                strCode = strCode.Replace("M", "N");

            // Replace non-leading characters.
            strCode = strCode.Replace("KN", "N ");
            strCode = strCode.Replace("K", "C");
            strCode = strCode.Replace("SCH", "S  ");
            strCode = strCode.Replace("PH", "F ");
            strCode = strCode.Replace("AW", "A ");

            //put the first char back
            strCode = FirstChar + strCode;


            // Remove all blanks from name.
            strCode = strCode.Replace(" ", "");

            // Replace H with adjacent consonant with just consonant.
            strCode = vRemoveH(strCode);



            // Remove all blanks from name.
            strCode = strCode.Replace(" ", "");

            // Eliminate all adjacent duplicate characters.
            // Eliminate all adjacent duplicate characters.
            strCode = vRemoveDupChar(strCode);


            // Remove all blanks from name.
            strCode = strCode.Replace(" ", "");

            // Perform last rule which makes the following substitutions until
            // no more are possible or there is only one character left.
            //    substitution 1:  remove trailing S or A.
            //    substitution 2:  if trailing AY and length > 2, replace AY with Y.
            strCode = vHandleSAAYRule(strCode);


            // Remove all blanks from name.

            strCode = strCode.Replace(" ", "");

            return strCode;
        }



        public static string TranslateNickName(string InName)
        {
            /*this is database driven sort of*/
            //Trying to limit the number of dsatabase calls when possible
            //run this sql statement against the CCH database to generate the code if NickNames change
            /*
             * Select 'case "' + NickName + '":' + CHAR(10) +' ret = "' + RealName + '";' + CHAR(10) + 'break;'
			from NickName                    

             * 
             * 
             * 
             * */
            string ret = InName;

            switch (InName)
            {

                case "AL":
                    ret = "ALBERT";
                    break;
                case "ALEC":
                    ret = "ALEXANDER";
                    break;
                case "ALFY":
                    ret = "ALFRED";
                    break;
                case "ANDY":
                    ret = "ANDREW";
                    break;
                case "ANNY":
                    ret = "ANN(E)";
                    break;
                case "ART":
                    ret = "ARTHUR";
                    break;
                case "ARTY":
                    ret = "ARTHUR";
                    break;
                case "BECKY":
                    ret = "REBECCA";
                    break;
                case "BEN":
                    ret = "BENJAMIN";
                    break;
                case "BENNY":
                    ret = "BENJAMIN";
                    break;
                case "BESS":
                    ret = "ELIZABETH";
                    break;
                case "BESSY":
                    ret = "ELIZABETH";
                    break;
                case "BETH":
                    ret = "ELIZABETH";
                    break;
                case "BETSY":
                    ret = "ELIZABETH";
                    break;
                case "BETTE":
                    ret = "ELIZABETH";
                    break;
                case "BETTY":
                    ret = "ELIZABETH";
                    break;
                case "BILL":
                    ret = "WILLIAM";
                    break;
                case "BILLY":
                    ret = "WILLIAM";
                    break;
                case "BOB":
                    ret = "ROBERT";
                    break;
                case "BOBBY":
                    ret = "ROBERT";
                    break;
                case "CHARIN":
                    ret = "SHARON";
                    break;
                case "CHAS":
                    ret = "CHARLES";
                    break;
                case "CHERYL":
                    ret = "SHARON";
                    break;
                case "CHUCK":
                    ret = "CHARLES";
                    break;
                case "CINDE":
                    ret = "CYNTHIA";
                    break;
                case "CINDY":
                    ret = "CYNTHIA";
                    break;
                case "CURT":
                    ret = "CURTIS";
                    break;
                case "DAN":
                    ret = "DANIEL";
                    break;
                case "DANNY":
                    ret = "DANIEL";
                    break;
                case "DAVE":
                    ret = "DAVID";
                    break;
                case "DAVEY":
                    ret = "DAVID";
                    break;
                case "DAVY":
                    ret = "DAVID";
                    break;
                case "DEE":
                    ret = "DOLORES";
                    break;
                case "DENNY":
                    ret = "DENNIS";
                    break;
                case "DICK":
                    ret = "RICHARD";
                    break;
                case "DICKY":
                    ret = "RICHARD";
                    break;
                case "DON":
                    ret = "DONALD";
                    break;
                case "DONNY":
                    ret = "DONALD";
                    break;
                case "DOT":
                    ret = "DOROTHY";
                    break;
                case "DOTTY":
                    ret = "DOROTHY";
                    break;
                case "DOUG":
                    ret = "DOUGLAS";
                    break;
                case "DOUGY":
                    ret = "DOUGLAS";
                    break;
                case "DUWAYNE":
                    ret = "DUANE";
                    break;
                case "DWANE":
                    ret = "DUANE";
                    break;
                case "DWYANE":
                    ret = "DUANE";
                    break;
                case "ED":
                    ret = "EDWARD";
                    break;
                case "EDDY":
                    ret = "EDWARD";
                    break;
                case "EDGAR":
                    ret = "EDWARD";
                    break;
                case "ELSA":
                    ret = "ELIZABETH";
                    break;
                case "ELSY":
                    ret = "ELIZABETH";
                    break;
                case "ERNY":
                    ret = "ERNEST";
                    break;
                case "EVA":
                    ret = "EVELYN";
                    break;
                case "EVE":
                    ret = "EVELYN";
                    break;
                case "FLO":
                    ret = "FLORENCE";
                    break;
                case "GAIL":
                    ret = "GAYLE";
                    break;
                case "GAY":
                    ret = "GAYLE";
                    break;
                case "GAYE":
                    ret = "GAYLE";
                    break;
                case "GENE":
                    ret = "EUGENE";
                    break;
                case "GEO":
                    ret = "GEORGE";
                    break;
                case "GER":
                    ret = "JERALD";
                    break;
                case "GERRY":
                    ret = "GERALD";
                    break;
                case "GERY":
                    ret = "JERALD";
                    break;
                case "GINNY":
                    ret = "VIRGINIA";
                    break;
                case "HANK":
                    ret = "HENRY";
                    break;
                case "HOWY":
                    ret = "HOWARD";
                    break;
                case "JACK":
                    ret = "JOHN";
                    break;
                case "JANY":
                    ret = "JEAN";
                    break;
                case "JEN":
                    ret = "JENNIFER";
                    break;
                case "JERRY":
                    ret = "JEROME";
                    break;
                case "JERY":
                    ret = "JERALD";
                    break;
                case "JIMMY":
                    ret = "JAMES";
                    break;
                case "JO":
                    ret = "JOSEPHINE";
                    break;
                case "JOE":
                    ret = "JOSEPH";
                    break;
                case "JOHNATHON":
                    ret = "JOHN";
                    break;
                case "JOHNNY":
                    ret = "JOHN";
                    break;
                case "JONATHON":
                    ret = "JOHN";
                    break;
                case "KATE":
                    ret = "CATHERINE";
                    break;
                case "KATHY":
                    ret = "CATHERINE";
                    break;
                case "KATY":
                    ret = "CATHERINE";
                    break;
                case "KAY":
                    ret = "CATHERINE";
                    break;
                case "KAYE":
                    ret = "CATHERINE";
                    break;
                case "KEN":
                    ret = "KENNETH";
                    break;
                case "KENNY":
                    ret = "KENNETH";
                    break;
                case "KITTY":
                    ret = "CATHERINE";
                    break;
                case "KURT":
                    ret = "CURTIS";
                    break;
                case "LANNY":
                    ret = "LAWRENCE";
                    break;
                case "LARRY":
                    ret = "LAWRENCE";
                    break;
                case "LELAND":
                    ret = "LEE";
                    break;
                case "LENNY":
                    ret = "LEONARD";
                    break;
                case "LEROY":
                    ret = "LEE";
                    break;
                case "LES":
                    ret = "LESTER";
                    break;
                case "LEWY":
                    ret = "LEWIS";
                    break;
                case "LIBBY":
                    ret = "ELIZABETH";
                    break;
                case "LIN":
                    ret = "LYNNE";
                    break;
                case "LINN":
                    ret = "LYNNE";
                    break;
                case "LIS":
                    ret = "ELIZABETH";
                    break;
                case "LISA":
                    ret = "ELIZABETH";
                    break;
                case "LIZ":
                    ret = "ELIZABETH";
                    break;
                case "LIZZY":
                    ret = "ELIZABETH";
                    break;
                case "LOUY":
                    ret = "LOUIS";
                    break;
                case "MADGE":
                    ret = "MARGARET";
                    break;
                case "MAE":
                    ret = "MAYE";
                    break;
                case "MAGGY":
                    ret = "MARGARET";
                    break;
                case "MAMY":
                    ret = "MARGARET";
                    break;
                case "MARJORY":
                    ret = "MARGARET";
                    break;
                case "MAX":
                    ret = "MAXIMILLIAN";
                    break;
                case "MEG":
                    ret = "MARGARET";
                    break;
                case "MEL":
                    ret = "MELVIN";
                    break;
                case "MICKEY":
                    ret = "MICHAEL";
                    break;
                case "MIKE":
                    ret = "MICHAEL";
                    break;
                case "MIKY":
                    ret = "MICHAEL";
                    break;
                case "MILLY":
                    ret = "MILDRED";
                    break;
                case "MO":
                    ret = "MAURICE";
                    break;
                case "MOE":
                    ret = "MAURICE";
                    break;
                case "NAN":
                    ret = "NANCY";
                    break;
                case "NANNY":
                    ret = "NANCY";
                    break;
                case "PAT":
                    ret = "PATRICIA";
                    break;
                case "PATTY":
                    ret = "PATRICIA";
                    break;
                case "PEG":
                    ret = "MARGARET";
                    break;
                case "PEGGY":
                    ret = "MARGARET";
                    break;
                case "PETE":
                    ret = "PETER";
                    break;
                case "PHIL":
                    ret = "PHILLIP";
                    break;
                case "RAY":
                    ret = "RAYMOND";
                    break;
                case "RICH":
                    ret = "RICHARD";
                    break;
                case "RICK":
                    ret = "RICHARD";
                    break;
                case "RICKEY":
                    ret = "RICHARD";
                    break;
                case "RICKY":
                    ret = "RICHARD";
                    break;
                case "ROB":
                    ret = "ROBERT";
                    break;
                case "ROBBY":
                    ret = "ROBERT";
                    break;
                case "RON":
                    ret = "RONALD";
                    break;
                case "RONNY":
                    ret = "RONALD";
                    break;
                case "RUSS":
                    ret = "RUSSELL";
                    break;
                case "SAM":
                    ret = "SAMUEL";
                    break;
                case "SAMMY":
                    ret = "SAMUEL";
                    break;
                case "SUE":
                    ret = "SUZANNE";
                    break;
                case "SUSY":
                    ret = "SUZANNE";
                    break;
                case "SUZY":
                    ret = "SUZANNE";
                    break;
                case "TED":
                    ret = "THEODORE";
                    break;
                case "TEDDY":
                    ret = "THEODORE";
                    break;
                case "TERRY":
                    ret = "TERENCE";
                    break;
                case "THEO":
                    ret = "THEODORE";
                    break;
                case "TIM":
                    ret = "TIMOTHY";
                    break;
                case "TOM":
                    ret = "THOMAS";
                    break;
                case "TOMMY":
                    ret = "THOMAS";
                    break;
                case "TONY":
                    ret = "ANTHONY";
                    break;
                case "VAL":
                    ret = "VALENTINE";
                    break;
                case "VIC":
                    ret = "VICTORIA";
                    break;
                case "VICKY":
                    ret = "VICTORIA";
                    break;
                case "WILL":
                    ret = "WILLIAM";
                    break;
                case "WILLY":
                    ret = "WILLIAM";
                    break;
                case "WM":
                    ret = "WILLIAM";
                    break;






            }

            return ret;


        }




        public static string vHandleSAAYRule(string strName)
        {
            // If empty string, then skip rule.


            if (strName.Length == 0)
                return "";

            string m_strName = strName;
            // Handle first subrule to remove trailing S and A's.

            // Get length of name.
            int nCurrPos = m_strName.Length - 1;

            // Get last character in name.
            string cLastChar = m_strName.Substring(nCurrPos);

            // Iteratively replace trailing S and A's.
            while ((cLastChar == "S" || cLastChar == "A") &&
               nCurrPos > 1)
            {
                // Blank out S or A.

                //m_strName.SetAt(nCurrPos, ' ');
                m_strName = m_strName.Substring(0, nCurrPos);

                // Move one character back.
                nCurrPos--;

                // Get next character.
                cLastChar = m_strName.Substring(nCurrPos);
            }

            // Handle second subrule to replace trailing AY with Y.
            bool nFoundAY = true;

            // Iteratively replace AY with Y.
            while (cLastChar == "Y" && nCurrPos > 2 && nFoundAY)
            {
                if (m_strName.Substring(nCurrPos - 1, 1) == "A")
                {
                    // If last two characters are AY then replace with "Y ".
                    m_strName = m_strName.Substring(0, nCurrPos - 1) + "Y";


                    // Move one character back.
                    nCurrPos--;

                    // Get next character.
                    cLastChar = m_strName.Substring(nCurrPos);
                }
                else
                    // Stop looking.
                    nFoundAY = false;
            }
            return m_strName;
        }

        public static string vRemoveDupChar(string strName)
        {
            string m_strName = strName;
            for (int si = 0; si < m_strName.Length - 1; si++)
            {
                if (m_strName.Substring(si, 1) == m_strName.Substring(si + 1, 1))
                {
                    if (si > 0)
                        m_strName = m_strName.Substring(0, si) + " " + m_strName.Substring(si + 1);
                    else
                        m_strName = " " + m_strName.Substring(si + 1);
                }
            }
            return m_strName;
        }




        public static string vRemoveH(string strCode)
        {
            // If empty string, then skip rule.
            byte[] oldBytes = System.Text.ASCIIEncoding.ASCII.GetBytes(strCode);
            char[] m_strName = System.Text.ASCIIEncoding.ASCII.GetChars(oldBytes);

            if (m_strName.Length == 0)
                return ""; ;

            // Get length of name.
            int sNameLength = m_strName.Length;

            int sCurrent = 0;

            while (sCurrent < sNameLength - 1)
            {
                if (m_strName[sCurrent] == 'H' &&
                    m_strName[sCurrent + 1] != 'A')
                    m_strName[sCurrent] = ' ';
                else
                {
                    if (m_strName[sCurrent] != 'A' &&
                        m_strName[sCurrent + 1] == 'H')
                    {
                        m_strName[sCurrent + 1] = ' ';

                        // Increment an extra space to skip
                        // over newly added blank.
                        sCurrent++;
                    }
                }

                sCurrent++;
            }

            // Replace H with blank if it is the last character
            // and there is at least one other character present.

            if (m_strName[sNameLength - 1] == 'H' && sNameLength > 1)
                m_strName[sNameLength - 1] = ' ';
            byte[] strBytes = ASCIIEncoding.ASCII.GetBytes(m_strName);
            string strReturn = ASCIIEncoding.ASCII.GetString(strBytes);
            return strReturn;
        }




        private static string vReplaceLeadingK(string strCode)
        {

            byte[] oldBytes = System.Text.ASCIIEncoding.ASCII.GetBytes(strCode);
            char[] m_strName = System.Text.ASCIIEncoding.ASCII.GetChars(oldBytes);

            if (m_strName.Length == 0)
                return ""; ;


            if (m_strName[0] == 'K')
                m_strName[0] = 'C';


            byte[] strBytes = ASCIIEncoding.ASCII.GetBytes(m_strName);
            string strReturn = ASCIIEncoding.ASCII.GetString(strBytes);
            return strReturn;
        }







    }

}
