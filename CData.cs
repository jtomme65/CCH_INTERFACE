using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Data;

/*
    * name: CData
    * developer:John W Tomme 
    * Date:June16, 2003  
    * parameters:  none
    * description:  Class used to encapsulate certain functions 
                within ADO.Net so to better facilitate
                development in that environment.
    * Threading:	Due to the requirements with the DataReader object
                    Each Thread must create its own CData object
    * ToDo:		Finish Commenting Code;
    */
namespace CCH_AFIS
{
    public class CData
    {

        //Member Variables
        public SqlConnection oSQLConn; // = new SqlConnection();

        /*
        * name: CData
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:  none
        * returns:  object of type CData
        * description:  Constructor Method
        */
        

        public CData(string conn, bool provideConnectionString)
        {
            oSQLConn = new SqlConnection();
            //Connection string must be set for connection before it may be used
            //ErrorLog.write(conn);
            oSQLConn.ConnectionString = conn;
        }

        public CData(bool UseWindowsCredentials, string DatabaseName)
        {
            oSQLConn = new SqlConnection();
            //Connection string must be set for connection before it may be used
            oSQLConn.ConnectionString = "Data Source=(local);" +
                            "Initial Catalog=" + DatabaseName + ";" +
                            "Integrated Security=SSPI";

        }

        /*
        * name:   GetConnection
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:  none
        * returns:  SqlConnection Object
        * description: if there is a need to use the connection object outside of this class
        *			   it is provided here
        */
        public SqlConnection GetConnection()
        {
            return oSQLConn;
        }

        /*
        * name: ConnectionString   
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:  none
        * returns:  void
        * description:  //method for manually setting the connection string
        * this could be used for bypassing the connection string
        * provided in Config.xml
        */
        public void ConnectionString(string strConnection)
        {
            oSQLConn.ConnectionString = strConnection;
        }

        /*
        * name:   SaveDataTable
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:  none
        * returns:	string
                    string
                    System.Data.DataSet
                    bool
        * description:  method to Save a specified datatable located inside a DataSet passed in by parameter
        */
        public bool SaveDataTable(string tSQL, string tTableName, DataSet ds, bool UpdateIdentity)
        {
            try
            {
                Utilities.LogEvent(tSQL);
                //DataTable Object Created
                DataTable dt = ds.Tables[tTableName];
                //ds.WriteXml(@"C:\TestwithSchema.xml",System.Data.XmlWriteMode.WriteSchema);
                //ds.WriteXml(@"C:\TestwithoutSchema.xml",System.Data.XmlWriteMode.IgnoreSchema);

                //DataAdapter does the actual saving of data
                //tSQL contains ex:"Select * from tbValues"
                //allows the adapter to gather details about the target
                //table from the server or provider
                SqlDataAdapter da = new SqlDataAdapter(tSQL, oSQLConn);
                //now based on the schema data in the adapter the command builder
                //can build the necessary statements
                SqlCommandBuilder cmd = new SqlCommandBuilder(da);
                //build the statements
                da.InsertCommand = cmd.GetInsertCommand();
                da.UpdateCommand = cmd.GetUpdateCommand();
                da.DeleteCommand = cmd.GetDeleteCommand();
                if (UpdateIdentity == true)
                {
                    //used to retrieve Identity Column information
                    //if needed
                    SaveByProcedure(dt, tTableName);
                }
                else
                {
                    //Data Adapter takes care of business
                    //inserts any rows that need inserting
                    //does any updates
                    //deletes any rows
                    da.Update(dt);
                }
                return true;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message + " sql:" + tSQL);
                return false;
            }
        }


        /*
        * name:   SaveByProcedure
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:	System.Data.DataTable string
        * returns:  
        * description: assumes a stored procedure within sql server named as
                        the tableName appended to "spSave"
                        ex: the table "tbValues" would have a procedure
                        named "spSavetbValues" with all the fields except the identity
                        column as parameters and one out parameter to retrieve the
                        PrimaryKey Identity column.
        * Assumptions:	Insert New Row only 
                        Primary Identity Column is the 1st column
                        Procedure parameters must be names "@" + "fieldName"
                            ex: fdDate -> "@fdDate";
        */
        public void SaveByProcedure(DataTable dt, string tTableName)
        {

            try
            {
                //create the procedure name according to Convention
                string spName = "spSave" + tTableName;

                //Change the Readolnly ability of the Primary keyt
                //Because we are going to change it
                dt.Columns[0].ReadOnly = false;
                //go through every row in the offered data set
                foreach (DataRow dr in dt.Rows)
                {
                    //If this isn't Added then it Should be an Update
                    if (dr.RowState == DataRowState.Added)
                    {
                        //create new command
                        SqlCommand cmd = new SqlCommand(spName, oSQLConn);
                        //create the parematers for the stored procedure        
                        //starting from 1 instead of 0 to avoid the primary key stored
                        // in the [0] position
                        for (int i = 1; i < dt.Columns.Count; i++)
                        {
                            cmd.Parameters.AddWithValue("@" + dt.Columns[i].ColumnName, dr[i]);
                        }
                        //add the out parameter where the created Identity Column will be stored        
                        SqlParameter par = cmd.Parameters.Add("@KeyVal", SqlDbType.Int);
                        //set the direction of the parameter
                        par.Direction = ParameterDirection.Output;

                        //string tCommand = cmd.CommandText; debug only for "What Happened?!"

                        //execute command for no returned resultset ... much faster
                        cmd.ExecuteScalar();
                        int iReturn = Convert.ToInt32(cmd.Parameters["@KeyVal"].Value);
                        //now update our local dataset with the Server created Identity Column
                        dr[0] = iReturn;
                        //sets the row to its default status
                        //when a data adapter encounters this row it will assume no work to be done
                        //also will force any constraints on the local data set to fire
                        //such as cascade child records
                        dr.AcceptChanges();
                    }
                }
                //Set the Indentity COlumn back to read only
                dt.Columns[0].ReadOnly = true;
            }
            finally
            {
                //Set the Indentity COlumn back to read only
                dt.Columns[0].ReadOnly = true;
            }
        }

        public int getMaxID(string AdditionalInfo, string fieldName)
        {


            int ireturn = 0;
            string type = "";
            bool dualParameter = false;
            bool foundFieldName = false;

            switch (fieldName)
            {
                case "RAPSHEET":
                    type = "S";
                    foundFieldName = true;
                    break;
                case "MPINumber":
                    type = "P";
                    foundFieldName = true;
                    break;
                case "MNINumber":
                    type = "N";
                    foundFieldName = true;
                    break;
                case "MLINumber":
                    type = "L";
                    foundFieldName = true;
                    break;
                case "PIDNumber":
                    type = "D";
                    foundFieldName = true;
                    break;
                case "ArrestNumber":
                    type = "R";
                    dualParameter = true;
                    foundFieldName = true;
                    break;
                case "OffenseNumber":
                    type = "O";
                    dualParameter = true;
                    foundFieldName = true;
                    break;
                case "ADRNumber":
                    type = "A";
                    dualParameter = true;
                    foundFieldName = true;
                    break;
                case "DSPNumber":
                    type = "P";
                    dualParameter = true;
                    foundFieldName = true;
                    break;
                case "FVNumber":
                    type = "F";
                    dualParameter = true;
                    foundFieldName = true;
                    break;
            }



            string sql = "";
            if (type == "")
            {
                sql = "Select IsNull(Max(" + fieldName + "),0) as cnt from " + AdditionalInfo;
                Utilities.LogEvent("Query Called for Max:" + sql);
            }
            else
            {
                if (dualParameter)
                {
                    sql = "Begin exec CV_SP_GET_CCH_NUMBER '" + AdditionalInfo + "','" + type + "' End;";

                }
                else
                {
                    sql = "Begin exec CV_SP_GET_INDEX_NUMBER '" + type + "' End;";
                }
                Utilities.LogEvent("Stored Procedure Called:" + sql);
            }
            try
            {

                SqlDataReader dr = GetDataReader(sql);


                if (dr.HasRows)
                {
                    dr.Read();

                    ireturn = Convert.ToInt32(dr[0]);

                }
                dr.Close();
                //this means that it was handled by the stored procedure.
                if (!foundFieldName)
                    ireturn++;
                return ireturn;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message + " sql:" + sql);
                return 0;

            }



        }


        /*
        * name:   PopulateDataSet
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:	string
                        string
                        System.Data.DataSet
        * returns:  
        * description:  Populates offered dataset with a new DataTable based on the
                        on the SQL query parameter
        */
        public DataSet PopulateDataSet(string tSQL, string tTableName, DataSet ds)
        {
            try
            {
                SqlDataAdapter da = new SqlDataAdapter(tSQL, oSQLConn);
                //populates any constraints or defaults from the server
                da.FillSchema(ds, SchemaType.Source, tTableName);
                da.Fill(ds, tTableName);
                return ds;
            }
            catch (Exception ex)
            {
                string t = ex.Message;
                Utilities.LogError(t + " " + tSQL);
                return ds;
            }
        }

        /*
        * name: GetDataReader   
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:  string
        * returns:  System.Data.SqlClient.SqlDataReader
        * description: ecapsulates the creation of a SqlDataReader Object
                        The caller must close the SqlDataReader Object
                        when complete. Once opened no other actions may occur against the Connection
                        object associated with this reader. 
        * Assumptions: Not a thread-safe function
        */
        public SqlDataReader GetDataReader(string tSQL)
        {
            // Create the Reader
            SqlDataReader Reader;
            //Utilities.LogEvent(tSQL);
            try
            {
                //new command object
                SqlCommand cmd = new SqlCommand(tSQL, oSQLConn);
                if (oSQLConn.State != ConnectionState.Open)
                {
                    //					oSQLConn.ConnectionString = GetConnectionString();			
                    oSQLConn.Open();
                }

                Reader = cmd.ExecuteReader();
            }
            catch (Exception ex)
            {

                Utilities.LogError(ex.Message + "SQL:\n" + tSQL);

                return null;
            }

            return Reader;
        }

        /*
        * name:   
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:  none
        * returns:		string
                        string
                        System.Data.DataSet
                        bool
        * description:  Creates an empty DataSet for inserting a number 
                        of records. This is often used in conjunction 
                        "AddForeignKeyConstraint" to Create a "mini" 
                        database in memory complete with cascading ForeignKeys
        */
        public DataSet GetEmptyDataSet(string tSQL, string tTableName, DataSet ds, bool AutoIncrement)
        {
            Utilities.LogEvent(tSQL);
            try
            {
                //new SqlDataAdapter to acquire and transform schema information
                //Based on the query ex:"Select * from tbValues"
                SqlDataAdapter da = new SqlDataAdapter(tSQL, oSQLConn);
                //Populates columns and constraints
                da.FillSchema(ds, SchemaType.Source, tTableName);
                //set the auto increment flag if necessary
                //this is only for local data when saving to the dagtabase
                //should use save by procedure to populate the auto increment
                //from the identity column in the database
                if (AutoIncrement)
                {
                    //get the name of the Primary Key field
                    DataColumn dc = ds.Tables[tTableName].Columns[0];
                    //Go get what is currently the next available int
                    SqlDataReader dre = GetDataReader("Select ISNULL(Max(" + dc.ColumnName + "),0) From " + tTableName);
                    while (dre.Read())
                    {
                        int ID = Convert.ToInt32(dre[0]);
                        dc.AutoIncrementSeed = ID + 1;
                    }
                    dre.Close();
                    dc.AutoIncrement = true;
                    dc.AutoIncrementStep = 1;
                }

                //send the whole dataset back
                return ds;
                //
            }
            catch (Exception ex)
            {
                //should log here but have not done it yet
                Utilities.LogError(ex.Message);
                return ds;
            }
        }






        /*
        * name: GetConnectionString
        * developer:John W Tomme 
        * Date:June16, 2003  
        * parameters:  none
        * returns:	   string
        * description: Reads file "Config.xml" from the current directory  
        */
        public string GetConnectionString(string path)
        {
            //define the connect string
            string lsConnString;
            //define the file location for Config.xml
            //			string pFile = Directory.GetCurrentDirectory() + "\\" + "Config.xml";
            //			string pFile = GetConfigXml();
            //			string pFile = "C:\\InetPub\\wwwroot\\adotest\\Config.xml";
            try
            {
                //new dataset to store the xml data
                DataSet objDataSet1 = new DataSet();
                //Read XML file
                //				objDataSet1.ReadXml(pFile);
                objDataSet1.ReadXml(path);
                DataTable objDataTable = objDataSet1.Tables[0];

                //Read values from datatable object and assign to variables
                string lsDS = System.Convert.ToString(objDataTable.Rows[0]["DataSource"]);
                string lsDatabase = System.Convert.ToString(objDataTable.Rows[0]["InitialCatalog"]);
                string lsUID = System.Convert.ToString(objDataTable.Rows[0]["UserID"]);
                string lsPWD = System.Convert.ToString(objDataTable.Rows[0]["Password"]);
                string lsIntSecurity = System.Convert.ToString(objDataTable.Rows[0]["IntegratedSecurity"]);

                lsConnString = "Data Source = " + lsDS +
                    "; initial catalog=" + lsDatabase;
                //this is for a local db with a trusted connection
                if (lsIntSecurity == "SSPI")
                {
                    lsConnString = lsConnString + ";Integrated Security = SSPI";
                }
                lsConnString = lsConnString + "; persist security info=False" +
                    "; user id=" + lsUID +
                    "; password=" + lsPWD +
                    "; packet size=4096";

                //Connection string returned succesfully
                return lsConnString;
            }
            catch (Exception ex)
            {
                //again should just log the error
                //to do: log the error	
                return ex.Message;
            }
        }



        public bool RunSQL(string tSQL)
        {
            return RunSQL(tSQL, 0);
        }

        public bool RunSQL(string tSQL, int errorCount)
        {
                        
            try
            {
                //new command object
                SqlCommand cmd = new SqlCommand(tSQL, oSQLConn);
                if (oSQLConn.State != ConnectionState.Open)
                {
                    //					oSQLConn.ConnectionString = GetConnectionString();			
                    oSQLConn.Open();
                }

                cmd.ExecuteNonQuery();
                
                return true;
            }
            catch (Exception ex)
            {
                if (errorCount < 4)
                {
                    System.Threading.Thread.Sleep(500);
                    int newErrorCount = errorCount + 1;
                    return RunSQL(tSQL, newErrorCount);
                }
                else
                {
                    Utilities.LogError(ex.Message + " sql:" + tSQL);
                    return false;
                }
                

            }
        }


        //used to run an sql and ignore the errors
        public bool RawRunSQL(string tSQL)
        {
            Utilities.LogEvent(tSQL);
            try
            {
                //new command object
                SqlCommand cmd = new SqlCommand(tSQL, oSQLConn);
                if (oSQLConn.State != ConnectionState.Open)
                {
                    //					oSQLConn.ConnectionString = GetConnectionString();			
                    oSQLConn.Open();
                }

                cmd.ExecuteNonQuery();
                return true;
            }
            catch (Exception ex)
            {
                Utilities.LogEvent(ex.Message + " sql:" + tSQL);
                return false;

            }




        }

        public int RunSQL(string tSQL, bool returnNumAffected)
        {
            Utilities.LogEvent(tSQL);
            try
            {
                //new command object
                SqlCommand cmd = new SqlCommand(tSQL, oSQLConn);
                if (oSQLConn.State != ConnectionState.Open)
                {
                    //					oSQLConn.ConnectionString = GetConnectionString();			
                    oSQLConn.Open();
                }

                int iReturn = cmd.ExecuteNonQuery();
                return iReturn;
            }
            catch (Exception ex)
            {
                Utilities.LogError(ex.Message);
                return 0;

            }





        }



        /*
        * name:   developer:John W Tomme Date:June16, 2003  
        * parameters:  none
        * returns:  
        * description:  
        */
        public void AddForeignKeyConstraint(string ParentTable, string ChildTable,
            string ParentField, string ChildField, System.Data.DataSet ds)
        {
            try
            {
                DataTable cChildTable = ds.Tables[ChildTable];
                DataTable cParentTable = ds.Tables[ParentTable];
                DataColumn cParent = cParentTable.Columns[ParentField];
                DataColumn cChild = cChildTable.Columns[ChildField];
                ForeignKeyConstraint fk = new ForeignKeyConstraint(ParentTable + "_" + ChildTable + "_" + ParentField, cParent, cChild);
                fk.UpdateRule = Rule.Cascade;
                fk.AcceptRejectRule = AcceptRejectRule.None;
            }
            catch
            {
            }
        }

    } // end class CData
}
