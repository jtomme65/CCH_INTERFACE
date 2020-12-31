
--Select * from @prospects

Select  top 100
Replace(convert(varchar(max),fdAuditTrailMessage),'File Returned:','') as x
--Convert(xml,Replace(convert(varchar(max),fdAuditTrailMessage),'File Returned:','')) as x,
--,*
from tbAuditTRail
where fdAuditTrailMessage like 'File Returned:%'
and fdAuditTrailDate > DateAdd(day, -2,getdate())
UNION ALL

Select  top 100 TRANS_TEXT as x
--, TRANS_TYPE as T, TRANS_SOURCE as SRC, Convert(xml,TRANS_TEXT) as x2
--,TRANS_DATE,TRANS_SOURCE, TRANS_COMPLETE 
--,subSTRING(trans_text,194,26) AS B
from AFIS_TRANSACTIONS
where 

--and 
TRANS_TEXT not like '%<user>omnitrak</user>%'
and TRANS_DATE > DateAdd(day, -2,getdate())




--File Returned: <case-information version="1.0">    <header>      <type-of-trans>SRCS</type-of-trans>      <date>20171016</date>      <dest-agency>KYKSP0000</dest-agency>      <orig-agency>KYKSP0000</orig-agency>      <tcn>15487125-130907</tcn>      <tcr>15487125-130907</tcr>      <case-id>111111111111</case-id>      <priority>4</priority>      <user>CCH</user>      <host>KSPCCHP4PROD</host>      <application>CCH</application>    </header>    <descriptor-data>      <cchSearchResult>I</cchSearchResult>      <cchNameSearchSidList>I</cchNameSearchSidList>      <cchNameSearchSidListRecord>        <cchNameSearchSidList>          <sid></sid>        </cchNameSearchSidList>      </cchNameSearchSidListRecord>    </descriptor-data>  </case-information>