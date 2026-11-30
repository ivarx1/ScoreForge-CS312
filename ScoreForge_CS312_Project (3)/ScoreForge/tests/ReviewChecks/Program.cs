using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using ScoreForge.Desktop.Database;
var name="SF_Test_"+Guid.NewGuid().ToString("N");
var store=new ReviewStore(name);
var settings=new SqlConnectionStringBuilder {DataSource=Environment.GetEnvironmentVariable("SCOREFORGE_SQL_INSTANCE")??@"(localdb)\MSSQLLocalDB",
    InitialCatalog=name, IntegratedSecurity=true,TrustServerCertificate=true};
void Check(bool ok){if(!ok) throw new Exception("Review integration assertion failed.");}
void Sql(string statement){using var db=new SqlConnection(settings.ConnectionString);db.Open();using var cmd=new SqlCommand(statement,db);cmd.ExecuteNonQuery();}
try
{
    store.Initialize([new JsonObject{["id"]=1,["player"]="O'Brien",["game"]="Rush",["points"]=120}]);
    Check(store.Options().Single().Id==1);
    store.Change("Create",1,0,[],"Pending","","admin",false);
    var row=store.List("O'Brien","Pending").Rows[0];
    int id=(int)row["ReviewId"]; byte[] version=(byte[])row["Revision"];
    Check(row["Note"]==DBNull.Value && store.List("missing","All").Rows.Count==0);
    Sql("ALTER TABLE dbo.ReviewHistory ADD CONSTRAINT RejectTestActor CHECK(Actor<>N'fail')");
    try {store.Change("Update",1,id,version,"Approved","ok","fail",false);throw new Exception("Expected audit failure");}
    catch(SqlException e) when(e.Number==547){}
    Check(store.CountApproved()==0 && store.List("","Pending").Rows.Count==1);
    store.Change("Update",1,id,version,"Approved","ok","admin",true);
    Check(store.CountApproved()==0);
    store.Change("Update",1,id,version,"Approved","ok","admin",false);
    Check(new ReviewStore(name).CountApproved()==1);
    row=store.List("Rush","Approved").Rows[0];
    store.Change("Delete",1,id,(byte[])row["Revision"],"Approved","","admin",false);
    Check(store.List("","All").Rows.Count==0);
    Sql("IF (SELECT COUNT(*) FROM dbo.ReviewHistory)<>3 THROW 50001,'Unexpected audit count',1;");
    Console.WriteLine("PASS: reader, scalar, binding table, search/filter, NULL, CRUD, persistence, commit and rollback.");
}
finally
{
    SqlConnection.ClearAllPools();
    settings.InitialCatalog="master";
    Sql($"IF DB_ID('{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END");
}
