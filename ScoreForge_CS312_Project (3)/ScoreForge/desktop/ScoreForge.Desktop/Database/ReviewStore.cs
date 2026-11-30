using System.Data;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

namespace ScoreForge.Desktop.Database;

internal sealed class ReviewStore
{
    private readonly string catalog;
    public ReviewStore(string catalog = "ScoreForgeReviews")
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(catalog, @"\A[A-Za-z][A-Za-z0-9_]{0,63}\z"))
            throw new ArgumentException("Invalid database name.");
        this.catalog=catalog;
    }
    private readonly string master = new SqlConnectionStringBuilder {
        DataSource = Environment.GetEnvironmentVariable("SCOREFORGE_SQL_INSTANCE") ?? @"(localdb)\MSSQLLocalDB",
        InitialCatalog = "master", IntegratedSecurity = true, TrustServerCertificate = true,
        ConnectTimeout = 8 }.ConnectionString;

    private SqlConnection Open(bool bootstrap = false)
    {
        var settings = new SqlConnectionStringBuilder(master);
        if (!bootstrap) settings.InitialCatalog = catalog;
        var db = new SqlConnection(settings.ConnectionString);
        try { db.Open(); return db; }
        catch { db.Dispose(); throw; }
    }

    public void Initialize(JsonObject[] scores)
    {
        using (var bootstrap = Open(true))
        using (var create = new SqlCommand("IF DB_ID(@name) IS NULL BEGIN DECLARE @sql nvarchar(200)=N'CREATE DATABASE '+QUOTENAME(@name); EXEC(@sql); END", bootstrap))
        {
            create.Parameters.Add("@name",SqlDbType.NVarChar,64).Value=catalog;
            create.ExecuteNonQuery();
        }
        using var db = Open();
        using var transaction = db.BeginTransaction(IsolationLevel.Serializable);
        using var schema = new SqlCommand(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Database","Schema.sql")), db, transaction);
        schema.ExecuteNonQuery();
        foreach (var row in scores.OrderBy(r => (int)r["id"]!))
        {
            using var copy = new SqlCommand("""
                UPDATE dbo.ScoreSnapshot SET PlayerName=@p,GameName=@g,Points=@v WHERE ScoreId=@id;
                IF @@ROWCOUNT=0 INSERT dbo.ScoreSnapshot VALUES(@id,@p,@g,@v);
                """, db, transaction);
            copy.Parameters.Add("@id",SqlDbType.Int).Value=(int)row["id"]!;
            copy.Parameters.Add("@p",SqlDbType.NVarChar,160).Value=(string)row["player"]!;
            copy.Parameters.Add("@g",SqlDbType.NVarChar,160).Value=(string)row["game"]!;
            copy.Parameters.Add("@v",SqlDbType.Int).Value=(int)row["points"]!;
            copy.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public List<ScoreOption> Options()
    {
        using var db=Open();
        using var cmd=new SqlCommand("SELECT ScoreId,PlayerName,GameName,Points FROM dbo.ScoreSnapshot ORDER BY ScoreId DESC",db);
        using var reader=cmd.ExecuteReader();
        var result=new List<ScoreOption>();
        while(reader.Read())
            result.Add(new(reader.GetInt32(0),$"#{reader.GetInt32(0)}  {reader.GetString(1)} · {reader.GetString(2)} · {reader.GetInt32(3)} pts"));
        return result;
    }

    public DataTable List(string term,string filter)
    {
        using var db=Open();
        using var cmd=new SqlCommand("""
            SELECT r.ReviewId,r.ScoreId,s.PlayerName,s.GameName,s.Points,r.Verdict,r.Note,r.Revision
            FROM dbo.ScoreReview r JOIN dbo.ScoreSnapshot s ON s.ScoreId=r.ScoreId
            WHERE (@filter='All' OR r.Verdict=@filter)
            AND (CHARINDEX(@term,s.PlayerName)>0 OR CHARINDEX(@term,s.GameName)>0 OR @term='')
            ORDER BY r.ReviewId DESC
            """,db);
        cmd.Parameters.Add("@term",SqlDbType.NVarChar,160).Value=term;
        cmd.Parameters.Add("@filter",SqlDbType.NVarChar,12).Value=filter;
        using var adapter=new SqlDataAdapter(cmd);
        var data=new DataTable();
        adapter.Fill(data);
        return data;
    }

    public int CountApproved()
    {
        using var db=Open();
        using var cmd=new SqlCommand("SELECT COUNT(*) FROM dbo.ScoreReview WHERE Verdict='Approved'",db);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Change(string action,int score,int id,byte[] revision,string verdict,string note,string actor,bool preview)
    {
        using var db=Open();
        using var tx=db.BeginTransaction();
        try
        {
            var sql=action switch {
                "Create"=>"INSERT dbo.ScoreReview(ScoreId,Verdict,Note) VALUES(@score,@verdict,@note)",
                "Update"=>"UPDATE dbo.ScoreReview SET Verdict=@verdict,Note=@note WHERE ReviewId=@id AND ScoreId=@score AND Revision=@version",
                "Delete"=>"DELETE dbo.ScoreReview WHERE ReviewId=@id AND ScoreId=@score AND Revision=@version",
                _=>throw new ArgumentException("Unknown action.") };
            using var write=new SqlCommand(sql,db,tx);
            write.Parameters.Add("@score",SqlDbType.Int).Value=score;
            write.Parameters.Add("@id",SqlDbType.Int).Value=id;
            write.Parameters.Add("@version",SqlDbType.VarBinary,8).Value=revision;
            write.Parameters.Add("@verdict",SqlDbType.NVarChar,12).Value=verdict;
            write.Parameters.Add("@note",SqlDbType.NVarChar,250).Value=string.IsNullOrWhiteSpace(note)?DBNull.Value:note;
            if(write.ExecuteNonQuery()!=1) throw new InvalidOperationException("This record changed. Refresh and select it again.");
            using var log=new SqlCommand("INSERT dbo.ReviewHistory(ScoreId,ActionName,Actor) VALUES(@score,@action,@actor)",db,tx);
            log.Parameters.Add("@score",SqlDbType.Int).Value=score;
            log.Parameters.Add("@action",SqlDbType.NVarChar,16).Value=action;
            log.Parameters.Add("@actor",SqlDbType.NVarChar,160).Value=actor;
            log.ExecuteNonQuery();
            if(preview) tx.Rollback(); else tx.Commit();
        }
        catch { if (tx.Connection != null) tx.Rollback(); throw; }
    }
}
internal sealed record ScoreOption(int Id,string Label) { public override string ToString()=>Label; }
