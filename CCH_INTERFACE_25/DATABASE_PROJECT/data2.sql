/****** Script for SelectTopNRows command from SSMS  ******/
with data as (SELECT [TRANS_ID]
      ,[TRANS_DATE]
      ,[TRANS_TYPE]
      ,[TRANS_SOURCE]
      ,[TRANS_TEXT]
      ,TRY_CAST(TRANS_TEXT AS XML) AS XDATA
      ,[TRANS_COMPLETE]
  FROM [CCH_SWITCH].[dbo].AFIS_TRANSACTIONS
  where TRANS_SOURCE = 'AFIS'
  and TRANS_TYPE = 'ADDR')
  ,FIELDS as (
    SELECT
        TRANS_ID,
        TRANS_DATE,
        TRANS_TYPE,
        TRANS_SOURCE,
        /*
<chargeRecord>
            <charge>
                <violationNo>01150</violationNo>
                <arrestOLiteral>FAILURE TO APPEAR</arrestOLiteral>
                <statuteNo>431.015</statuteNo>
                <num_counts>1</num_counts>
                <citationNo>EF34089</citationNo>
                <doo>20230804</doo>
                <codeASCF>01</codeASCF>
                <caseNo></caseNo>
                <disposition></disposition>
            </charge>
        </chargeRecord>
        */
        XDATA.value('(case-information/descriptor-data/citationNo/text())[1]', 'varchar(50)') AS descriptorCitationNo,
        --ori_fingerprinting_agency
        XDATA.value('(case-information/descriptor-data/ori_fingerprinting_agency/text())[1]', 'varchar(50)') AS ORI,
        XDATA.value('(case-information/descriptor-data/chargeRecord/charge/citationNo/text())[1]', 'varchar(50)') AS chargeCitationNo,
        XDATA.value('(case-information/header/type-of-trans/text())[1]', 'varchar(50)') AS TYPE_OF_TRANS,
        XDATA.value('(case-information/header/date/text())[1]', 'varchar(20)') AS CASE_DATE,
        XDATA.value('(case-information/header/dest-agency/text())[1]', 'varchar(50)') AS DEST_AGENCY,
        XDATA.value('(case-information/header/orig-agency/text())[1]', 'varchar(50)') AS ORIG_AGENCY,
        XDATA.value('(case-information/header/tcn/text())[1]', 'varchar(50)') AS TCN,
        XDATA.value('(case-information/header/tcr/text())[1]', 'varchar(50)') AS TCR,
        TRANS_TEXT,
        TRANS_COMPLETE,
        IIF(XDATA.value('(case-information/descriptor-data/citationNo/text())[1]', 'varchar(50)') IS NULL, 0, 1) AS HAS_descriptorCitationNo,
        IIF(XDATA.value('(case-information/descriptor-data/chargeRecord/charge/citationNo/text())[1]', 'varchar(50)') IS NULL, 0, 1) AS HAS_chargeCitationNo
        
    FROM data
    where trans_date between '2022-06-01' and '2023-12-31'
  )
  Select  ORI, DATEPART(month,TRANS_DATE) as mth,SUM(HAS_descriptorCitationNo) AS HAS_descriptorCitationNo,
  SUM(HAS_chargeCitationNo) AS HAS_chargeCitationNo
  from fields 
  GROUP BY DATEPART(month,TRANS_DATE)
    HAVING(SUM(HAS_descriptorCitationNo) > 10 OR SUM(HAS_chargeCitationNo) > 10)
  order by DATEPART(month,TRANS_DATE)