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
        XDATA.value('(case-information/descriptor-data/sidNo/text())[1]', 'varchar(50)') AS [SID],
        XDATA.value('(case-information/descriptor-data/fbiName/text())[1]', 'varchar(50)') AS [FullName],
        XDATA.value('(case-information/descriptor-data/dob/text())[1]', 'varchar(50)') AS [DOB],
        --ori_fingerprinting_agency
        XDATA.value('(case-information/descriptor-data/ori_fingerprinting_agency/text())[1]', 'varchar(50)') AS ORI,
        XDATA.value('(case-information/descriptor-data/chargeRecord/charge/citationNo/text())[1]', 'varchar(50)') AS chargeCitationNo,
        XDATA.value('(case-information/descriptor-data/chargeRecord/charge/statuteNo/text())[1]', 'varchar(50)') AS statuteNo1,
        XDATA.value('(case-information/descriptor-data/chargeRecord/charge/statuteNo/text())[2]', 'varchar(50)') AS statuteNo2,
        --statuteNo3
        XDATA.value('(case-information/descriptor-data/chargeRecord/charge/statuteNo/text())[3]', 'varchar(50)') AS statuteNo3,
        --statuteNo4
        XDATA.value('(case-information/descriptor-data/chargeRecord/charge/statuteNo/text())[4]', 'varchar(50)') AS statuteNo4,
        --statuteNo5
        XDATA.value('(case-information/descriptor-data/chargeRecord/charge/statuteNo/text())[5]', 'varchar(50)') AS statuteNo5,
        XDATA.value('(case-information/header/type-of-trans/text())[1]', 'varchar(50)') AS TYPE_OF_TRANS,
        XDATA.value('(case-information/header/date/text())[1]', 'varchar(20)') AS ARREST_DATE,
        XDATA.value('(case-information/header/dest-agency/text())[1]', 'varchar(50)') AS DEST_AGENCY,
        XDATA.value('(case-information/header/orig-agency/text())[1]', 'varchar(50)') AS ORIG_AGENCY,
        XDATA.value('(case-information/header/tcn/text())[1]', 'varchar(50)') AS TCN,
        XDATA.value('(case-information/header/tcr/text())[1]', 'varchar(50)') AS TCR,
        TRANS_TEXT,
        TRANS_COMPLETE,
        IIF(XDATA.value('(case-information/descriptor-data/citationNo/text())[1]', 'varchar(50)') IS NULL, 0, 1) AS HAS_descriptorCitationNo,
        IIF(XDATA.value('(case-information/descriptor-data/chargeRecord/charge/citationNo/text())[1]', 'varchar(50)') IS NULL, 0, 1) AS HAS_chargeCitationNo
        
    FROM data
    where trans_date between '2023-01-01' and '2023-12-31'

  )
--insert into AOC_TRIGGERS (CourtTriggerAssigmentID, SID, CitationNumber, FullName, DOB, ORI, ArrestDate, ArrestData, ForceTrap)
  Select top 10 
  statuteNo1,v1.ViolDescr v1d,
  statuteNo2,v2.ViolDescr v2d,
  statuteNo3,v3.ViolDescr v3d,
  statuteNo4,v4.ViolDescr v4d,
  statuteNo5,v5.ViolDescr v5d,
  TRANS_ID as [CourtTriggerAssigmentID],
  SID,
  chargeCitationNo as CitationNumber,
  FullName,
  TRY_CONVERT(datetime, STUFF(STUFF(FIELDS.[DOB], 5, 0, '-'), 8, 0, '-')) AS [DOB],
   ORI,
  TRY_CONVERT(datetime, STUFF(STUFF(FIELDS.[ARREST_DATE], 5, 0, '-'), 8, 0, '-')) AS [ArrestDate],
  TRANS_TEXT as ArrestData,
  0 AS ForceTrap,
  NULL AS DateTriggerSent,
  NULL AS TriggerSent,
  NULL AS CaseKey
  from FIELDS
  left outer join CTViolationCode v1 on FIELDS.statuteNo1 = v1.ViolCode
    left outer join CTViolationCode v2 on FIELDS.statuteNo2 = v2.ViolCode
    left outer join CTViolationCode v3 on FIELDS.statuteNo3 = v3.ViolCode
    left outer join CTViolationCode v4 on FIELDS.statuteNo4 = v4.ViolCode
    left outer join CTViolationCode v5 on FIELDS.statuteNo5 = v5.ViolCode

  where chargeCitationNo not in (Select CitationNumber from AOC_TRIGGERS)
  --ISNULL(descriptorCitationNo,'') <> chargeCitationNo
  and TRANS_ID not in (Select CourtTriggerAssigmentID from AOC_TRIGGERS)
  and TRANS_TEXT not like '%SERVING WARRANT%'
  and TRANS_TEXT not like '%FAILURE TO APPEAR%'


  /*
	Select newid() as [CourtTriggerAssigmentID]
	[SID] [varchar](20) NOT NULL,
	[CitationNumber] [varchar](20) NOT NULL,
	[FullName] [varchar](100) NULL,
	[DOB] [datetime] NULL,
	[ORI] [varchar](20) NULL,
	[ArrestDate] [datetime] NULL,
	[ArrestData] [varchar](max) NULL,
	[ForceTrap] [bit] NOT NULL,
	[DateTriggerSent] [datetime] NULL,
	[TriggerSent] [bit] NULL,
	[CaseKey] [int] NULL,
 CONSTRAINT [PK_AOC_TRIGGERS] PRIMARY KEY CLUSTERED 
(
	[CourtTriggerAssigmentID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
CREATE NONCLUSTERED INDEX [IDX_TRIGGER_ARREST_DATE] ON [dbo].[AOC_TRIGGERS]
(
	[ArrestDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
CREATE NONCLUSTERED INDEX [IDX_TRIGGER_CITATION] ON [dbo].[AOC_TRIGGERS]
(
	[CitationNumber] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
CREATE NONCLUSTERED INDEX [IDX_TRIGGER_NAME_DOB] ON [dbo].[AOC_TRIGGERS]
(
	[FullName] ASC,
	[DOB] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
CREATE NONCLUSTERED INDEX [IDX_TRIGGER_SENT] ON [dbo].[AOC_TRIGGERS]
(
	[TriggerSent] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
CREATE NONCLUSTERED INDEX [IDXTriggerSent] ON [dbo].[AOC_TRIGGERS]
(
	[TriggerSent] ASC
)
INCLUDE([CourtTriggerAssigmentID],[SID],[CitationNumber],[ArrestDate]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
ALTER TABLE [dbo].[AOC_TRIGGERS] ADD  CONSTRAINT [DF_AOC_TRIGGERS_CourtTriggerAssigmentID]  DEFAULT (newid()) FOR [CourtTriggerAssigmentID]
GO
ALTER TABLE [dbo].[AOC_TRIGGERS] ADD  DEFAULT ((0)) FOR [ForceTrap]
GO



  */