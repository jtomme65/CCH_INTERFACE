SELECT TOP (1000) [ViolCode]
      ,[ViolDescr]
      ,[KRS]
      ,[DEG]
      ,[Class]
      ,[CrimeLevel]
      ,[SexOffenseFlag]
      ,[Status]
      ,[EffectiveDate]
      ,[ExpirationDate]
  FROM [CCH_SWITCH].[dbo].[CTViolationCode]
  --where KRS like '%534%'
  Order by CrimeLevel, ViolCode, KRS

  Select distinct Class, CrimeLevel from CCH_SWITCH.dbo.CTViolationCode
  where CrimeLevel is not null
  Order by CrimeLevel
