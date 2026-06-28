using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace SkillBuddy.data.DataBaseManager
{
    #region Enum: Parameter Directions
    public enum QueryParameterDirection : int
    {
        // The parameter is an input parameter.
        Input = 1,
        // The parameter is capable of both input and output.
        Output = 2,
        // The parameter represents a return value from an 
        // operation such as a stored procedure, built-in
        // function, or user-defined function.
        Return = 3,
        InputOutput = 4
    }
    #endregion

    // Class to execute any kind of database query.
    public class DataManager : IDisposable
    {
        #region FIELDS
        private string strCommandText = string.Empty;
        private readonly List<SqliteParameter> oParameters = new List<SqliteParameter>();
        private bool blnLocalConn = true;
        #endregion

        #region Constructors
        public DataManager(string SqlString)
        {
            strCommandText = SqlString;
        }

        public DataManager(string SqlString, bool IsTextQuery)
        {
            strCommandText = SqlString;
        }
        #endregion

        #region Run Query - DataTable / DataSet / NonQuery / Scalar / Reader
        public DataTable? GetTable()
        {
            DataTable? dt = null;
            using var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);

            try
            {
                using var reader = oCmd.ExecuteReader();
                dt = new DataTable();
                dt.Load(reader);
            }
            catch (Exception)
            {
                throw; // preserve stack
            }
            finally
            {
                if (this.blnLocalConn && this.oConn != null)
                {
                    this.oConn.Close();
                }
            }

            return dt;
        }

        public async Task<DataTable?> GetTableAsync()
        {
            DataTable? dt = null;
            using var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);

            try
            {
                using var reader = await oCmd.ExecuteReaderAsync();
                dt = new DataTable();
                dt.Load(reader);
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                if (this.blnLocalConn && this.oConn != null)
                {
                    this.oConn.Close();
                }
            }

            return dt;
        }

        public DataSet GetDataSet()
        {
            var ds = new DataSet();
            using var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);

            try
            {
                using var reader = oCmd.ExecuteReader();
                while (!reader.IsClosed)
                {
                    var dt = new DataTable();
                    dt.Load(reader);
                    ds.Tables.Add(dt);
                }
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                if (this.blnLocalConn && this.oConn != null)
                {
                    this.oConn.Close();
                }
            }

            return ds;
        }

        public async Task<DataSet> GetDataSetAsync()
        {
            var ds = new DataSet();
            using var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);

            try
            {
                using var reader = await oCmd.ExecuteReaderAsync();
                while (!reader.IsClosed)
                {
                    var dt = new DataTable();
                    dt.Load(reader);
                    ds.Tables.Add(dt);
                }
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                if (this.blnLocalConn && this.oConn != null)
                {
                    this.oConn.Close();
                }
            }

            return ds;
        }

        public SqliteCommand GetCommand()
        {
            var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);
            return oCmd;
        }

        public int RunActionQuery()
        {
            int intRowsAffected = -1;
            using var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);

            try
            {
                intRowsAffected = oCmd.ExecuteNonQuery();
            }
            finally
            {
                if (this.blnLocalConn && this.oConn != null)
                    this.oConn.Close();
            }

            return intRowsAffected;
        }

        public async Task<int> RunActionQueryAsync()
        {
            int intRowsAffected = -1;
            using var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);

            try
            {
                intRowsAffected = await oCmd.ExecuteNonQueryAsync();
            }
            finally
            {
                if (this.blnLocalConn && this.oConn != null)
                    this.oConn.Close();
            }

            return intRowsAffected;
        }

        public object? GetScalar()
        {
            object? oRetVal = null;
            using var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);

            try
            {
                oRetVal = oCmd.ExecuteScalar();
            }
            finally
            {
                if (this.blnLocalConn && this.oConn != null)
                    this.oConn.Close();
            }

            return oRetVal;
        }

        public async Task<object?> GetScalarAsync()
        {
            object? oRetVal = null;
            using var oCmd = new SqliteCommand();
            this.InitQuery(oCmd);

            try
            {
                oRetVal = await oCmd.ExecuteScalarAsync();
            }
            finally
            {
                if (this.blnLocalConn && this.oConn != null)
                    this.oConn.Close();
            }

            return oRetVal;
        }

        public SqliteDataReader? ExecuteReader()
        {
            try
            {
                var oCmd = new SqliteCommand();
                this.InitQuery(oCmd);
                // Do NOT close the connection here because reader depends on it.
                return oCmd.ExecuteReader(CommandBehavior.CloseConnection);
            }
            catch
            {
                return null;
            }
        }

        public async Task<SqliteDataReader?> ExecuteReaderAsync()
        {
            try
            {
                var oCmd = new SqliteCommand();
                this.InitQuery(oCmd);
                return await oCmd.ExecuteReaderAsync(CommandBehavior.CloseConnection);
            }
            catch
            {
                return null;
            }
        }
        #endregion

        #region InitQuery
        private void InitQuery(SqliteCommand oCmd)
        {
            // determine if we should use a local connection
            blnLocalConn = (this.oConn == null);
            if (blnLocalConn)
            {
                this.oConn = new DataConnection();
                this.oConn.Open();
            }

            // assign the underlying SqliteConnection from DataConnection
            if (this.oConn == null || this.oConn.oConn == null)
                throw new InvalidOperationException("No open connection available.");

            oCmd.Connection = this.oConn.oConn;

            oCmd.CommandTimeout = 0;
            oCmd.CommandText = this.strCommandText;
            oCmd.CommandType = CommandType.Text;

            // add parameters
            foreach (var p in this.oParameters)
            {
                oCmd.Parameters.Add(p);
            }
        }
        #endregion

        #region Parameter handling
        public void AddIntegerPara(string Name, int? Value) => AddIntegerPara(Name, Value, QueryParameterDirection.Input);

        public void AddIntegerPara(string Name, int? Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value ?? (object)DBNull.Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddIntegerBigPara(string Name, long? Value) => AddIntegerBigPara(Name, Value, QueryParameterDirection.Input);

        public void AddIntegerBigPara(string Name, long? Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value ?? (object)DBNull.Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddVarcharPara(string Name, int Size, string? Value) => AddVarcharPara(Name, Size, Value, QueryParameterDirection.Input);

        public void AddVarcharPara(string Name, int Size, string? Value, QueryParameterDirection Direction)
        {
            object oValue = string.IsNullOrEmpty(Value) ? (object)DBNull.Value : Value!;
            var oPara = new SqliteParameter(Name, oValue)
            {
                Size = Size,
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddTextPara(string name, string? value, QueryParameterDirection direction = QueryParameterDirection.Input)
        {
            var oPara = new SqliteParameter(name, string.IsNullOrEmpty(value) ? (object)DBNull.Value : value)
            {
                Direction = GetParaType(direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddBoolPara(string Name, bool? Value) => AddBoolPara(Name, Value, QueryParameterDirection.Input);

        public void AddBoolPara(string Name, bool? Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value ?? (object)DBNull.Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddDatePara(string name, DateTime? value, QueryParameterDirection direction = QueryParameterDirection.Input)
        {
            var oPara = new SqliteParameter(name, value ?? (object)DBNull.Value)
            {
                Direction = GetParaType(direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddDateTimePara(string Name, DateTime Value) => AddDateTimePara(Name, Value, QueryParameterDirection.Input);
        public void AddDateTimePara(string Name, DateTime? Value) => AddDateTimePara(Name, Value, QueryParameterDirection.Input);

        public void AddDateTimePara(string Name, DateTime Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddDateTimePara(string Name, DateTime? Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value ?? (object)DBNull.Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddDecimalPara(string Name, byte Scale, byte Precision, decimal Value) => AddDecimalPara(Name, Scale, Precision, Value, QueryParameterDirection.Input);
        public void AddDecimalPara(string Name, byte Scale, byte Precision, decimal? Value) => AddDecimalPara(Name, Scale, Precision, Value, QueryParameterDirection.Input);

        public void AddDecimalPara(string Name, byte Scale, byte Precision, decimal Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value)
            {
                Direction = GetParaType(Direction),
                Scale = Scale,
                Precision = Precision
            };
            this.oParameters.Add(oPara);
        }

        public void AddDecimalPara(string Name, byte Scale, byte Precision, decimal? Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value ?? (object)DBNull.Value)
            {
                Direction = GetParaType(Direction),
                Scale = Scale,
                Precision = Precision
            };
            this.oParameters.Add(oPara);
        }

        public void AddFloatPara(string Name, double Value) => AddFloatPara(Name, Value, QueryParameterDirection.Input);
        public void AddFloatPara(string Name, double? Value) => AddFloatPara(Name, Value, QueryParameterDirection.Input);

        public void AddFloatPara(string Name, double Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddFloatPara(string Name, double? Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value ?? (object)DBNull.Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddGuidPara(string Name, Guid? Value) => AddGuidPara(Name, Value, QueryParameterDirection.Input);

        public void AddGuidPara(string Name, Guid? Value, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, Value ?? (object)DBNull.Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddVarBinaryPara(string Name, byte[]? oValue) => AddVarBinaryPara(Name, oValue, QueryParameterDirection.Input);

        public void AddVarBinaryPara(string Name, byte[]? oValue, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, oValue ?? (object)DBNull.Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public void AddNullValuePara(string Name) => AddNullValuePara(Name, QueryParameterDirection.Input);

        public void AddNullValuePara(string Name, QueryParameterDirection Direction)
        {
            var oPara = new SqliteParameter(Name, DBNull.Value)
            {
                Direction = GetParaType(Direction)
            };
            this.oParameters.Add(oPara);
        }

        public object? GetParaValue(string ParaName)
        {
            if (string.IsNullOrWhiteSpace(ParaName))
                return null;

            var name = ParaName.Trim().ToLower();
            foreach (var p in this.oParameters)
            {
                if (p.ParameterName != null && p.ParameterName.Trim().ToLower() == name)
                    return p.Value;
            }
            return null;
        }

        public void ClearParameters() => this.oParameters.Clear();
        #endregion

        #region Dispose & Connection Property
        public void Dispose()
        {
            try
            {
                if (this.oConn != null)
                {
                    this.oConn.Close();
                }
            }
            catch { }

            this.oParameters.Clear();
            GC.SuppressFinalize(this);
        }

        // Allow setting an external connection 
        private DataConnection? oConn = null;
        public DataConnection Connection
        {
            set
            {
                oConn = value ?? throw new ArgumentNullException(nameof(value));
            }
        }
        #endregion

        // Helper to map custom enum to ParameterDirection  
        private ParameterDirection GetParaType(QueryParameterDirection Direction)
        {
            return Direction switch
            {
                QueryParameterDirection.Output => ParameterDirection.InputOutput,
                QueryParameterDirection.Return => ParameterDirection.ReturnValue,
                QueryParameterDirection.InputOutput => ParameterDirection.InputOutput,
                _ => ParameterDirection.Input,
            };
        }
    }
}
