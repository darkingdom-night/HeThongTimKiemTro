using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;

namespace HeThongTimKiemTro.Data;

public sealed class Database : IDisposable
{
    private readonly DbConnection connection;
    private DbTransaction? transaction;
    private readonly object gate = new();
    public bool SqlServer { get; }
    public Database(IConfiguration config, IWebHostEnvironment env)
    {
        SqlServer = string.Equals(config["DatabaseProvider"],"SqlServer",StringComparison.OrdinalIgnoreCase);
        var cs = config.GetConnectionString(SqlServer ? "SqlServer" : "SQLite")!;
        if(SqlServer) {
            var b = new SqlConnectionStringBuilder(cs);
            var name = b.InitialCatalog;
            if(string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Cần tên database trong chuỗi kết nối SQL Server.");
            b.InitialCatalog="master";
            using var master=new SqlConnection(b.ConnectionString); master.Open();
            using var cmd=master.CreateCommand();
            cmd.CommandText="IF DB_ID(@name) IS NULL BEGIN DECLARE @sql nvarchar(max)=N'CREATE DATABASE '+QUOTENAME(@name); EXEC sys.sp_executesql @sql; END";
            cmd.Parameters.AddWithValue("@name",name); cmd.ExecuteNonQuery();
            connection=new SqlConnection(cs);
        } else connection=new SqliteConnection(cs);
        connection.Open();
        Exec(File.ReadAllText(Path.Combine(env.ContentRootPath,"Data",SqlServer?"schema.sqlserver.sql":"schema.sqlite.sql")));
    }
    private DbCommand Command(string sql,object?[] args)
    {
        var cmd=connection.CreateCommand(); cmd.Transaction=transaction;
        int n=0; cmd.CommandText=Regex.Replace(sql,@"\?",_=>"@p"+n++);
        if(n!=args.Length){cmd.Dispose();throw new ArgumentException("SQL parameters mismatch");}
        for(int i=0;i<args.Length;i++){
            var p=cmd.CreateParameter();p.ParameterName="@p"+i;
            p.Value=args[i] is null?DBNull.Value:(!SqlServer && args[i] is decimal d?(object)(double)d:args[i]!);
            cmd.Parameters.Add(p);
        }
        return cmd;
    }
    public List<Dictionary<string,object?>> All(string sql,params object?[] args)
    { lock(gate) { using var cmd=Command(sql,args); using var r=cmd.ExecuteReader(); var rows=new List<Dictionary<string,object?>>();
        while(r.Read()){var row=new Dictionary<string,object?>(); for(int i=0;i<r.FieldCount;i++){var v=r.IsDBNull(i)?null:r.GetValue(i);row[r.GetName(i)]=v is string s?s.TrimEnd():v;}rows.Add(row);} return rows; } }
    public Dictionary<string,object?>? One(string sql,params object?[] args)=>All(sql,args).FirstOrDefault();
    public int Exec(string sql,params object?[] args){lock(gate){using var cmd=Command(sql,args);return cmd.ExecuteNonQuery();}}
    public T Tx<T>(Func<T> action){lock(gate){using var tx=connection.BeginTransaction(IsolationLevel.Serializable);transaction=tx;try{var result=action();tx.Commit();return result;}catch{tx.Rollback();throw;}finally{transaction=null;}}}
    public static string Id()=>Guid.NewGuid().ToString("N");
    public static DateTime Now()=>DateTime.UtcNow;
    public void Dispose()=>connection.Dispose();
}
