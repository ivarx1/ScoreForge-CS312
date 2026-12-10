using System.Data;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using ScoreForge.Desktop.Database;

namespace ScoreForge.Desktop.Forms;

internal sealed class ReviewForm : Form
{
    private readonly ReviewStore store=new();
    private readonly BindingSource source=new();
    private readonly DataGridView grid=new() { Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,
        MultiSelect=false, SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill };
    private readonly ComboBox scores=ChoiceBox(350), verdict=ChoiceBox(110), filter=ChoiceBox(110);
    private readonly TextBox search=new(){Width=175,MaxLength=160}, note=new(){Width=220,MaxLength=250};
    private readonly Label summary=new(){AutoSize=true};
    private readonly string actor;
    private static ComboBox ChoiceBox(int width)=>new(){Width=width,DropDownStyle=ComboBoxStyle.DropDownList};
    private static FlowLayoutPanel Bar(int height)=>new(){Dock=DockStyle.Top,Height=height,Padding=new Padding(6),AutoScroll=true};
    private static Label Caption(string text)=>new(){Text=text,AutoSize=true,Margin=new Padding(5,8,3,3)};
    private FlowLayoutPanel[] bars=[];
    private static Button ButtonFor(string text, Func<Task> action)
    {
        var b=new Button {Text=text,AutoSize=true};
        b.Click+=async(_,_)=>await action();   // asynchronous event handler
        return b;
    }
    internal ReviewForm(JsonObject[] currentScores,string username)
    {
        actor=username;
        Text="ScoreForge | Tournament score reviews";
        Size=new Size(1080,620); MinimumSize=new Size(880,480); StartPosition=FormStartPosition.CenterParent;
        var criteria=Bar(45); var editor=Bar(74); var actions=Bar(52); bars=[criteria,editor,actions];
        verdict.Items.AddRange(new object[]{"Pending","Approved","Flagged"});
        filter.Items.AddRange(new object[]{"All","Pending","Approved","Flagged"});
        verdict.SelectedIndex=filter.SelectedIndex=0;
        criteria.Controls.AddRange(new Control[]{Caption("Player / game"),search,Caption("Status"),filter,ButtonFor("Search / refresh",()=>RunAsync(LoadRowsAsync))});
        editor.Controls.AddRange(new Control[]{Caption("Score"),scores,Caption("Verdict"),verdict,Caption("Note"),note});
        foreach(var op in new[]{"Create","Update","Delete"})
            actions.Controls.Add(ButtonFor(op,()=>RunAsync(()=>SaveAsync(op,false))));
        actions.Controls.Add(ButtonFor("Preview update (rollback)",()=>RunAsync(()=>SaveAsync("Update",true))));
        actions.Controls.Add(summary);
        Controls.Add(grid); Controls.Add(actions); Controls.Add(editor); Controls.Add(criteria);
        grid.DataSource=source;
        grid.SelectionChanged+=(_,_)=>SelectRecord();
        // ADO.NET calls are blocking I/O: run them on a worker thread with Task.Run and await the result,
        // so the window stays responsive while SQL Server / LocalDB starts up.
        Shown+=async(_,_)=>await RunAsync(async()=>{
            summary.Text="Connecting to SQL Server…";
            var options=await Task.Run(()=>{store.Initialize(currentScores);return store.Options();});
            if(IsDisposed)return;
            scores.Items.AddRange(options.ToArray());
            if(scores.Items.Count>0)scores.SelectedIndex=0;
            await LoadRowsAsync();
        });
        FormClosed+=(_,_)=>source.Dispose();
    }
    private async Task LoadRowsAsync()
    {
        string term=search.Text.Trim(), status=filter.Text;           // read controls on the UI thread
        var (table,approved)=await Task.Run(()=>(store.List(term,status),store.CountApproved()));
        if(IsDisposed)return;
        source.DataSource=table;                                       // bind back on the UI thread
        if(grid.Columns["Revision"] is DataGridViewColumn revision)revision.Visible=false;
        summary.Text=$"Shown: {source.Count}   Approved overall: {approved}";
        SelectRecord();
    }
    private DataRowView? Current=>grid.CurrentRow?.DataBoundItem as DataRowView;
    private void SelectRecord()
    {
        if(Current is not {} row)return;
        scores.SelectedItem=scores.Items.Cast<ScoreOption>().FirstOrDefault(s=>s.Id==(int)row["ScoreId"]);
        verdict.SelectedItem=row["Verdict"].ToString();
        note.Text=row["Note"]==DBNull.Value?"":row["Note"].ToString();
    }
    private async Task SaveAsync(string op,bool preview)
    {
        if(scores.SelectedItem is not ScoreOption score || verdict.SelectedIndex<0)
            throw new InvalidOperationException("Select a score and a verdict first.");
        var row=Current;
        if(op!="Create" && (row==null || (int)row["ScoreId"]!=score.Id))
            throw new InvalidOperationException("Select the review row you want to change. Its score cannot be reassigned.");
        if(op=="Delete" && MessageBox.Show(this,"Delete this review?","Confirm",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        if(op!="Delete" && verdict.Text=="Flagged" && string.IsNullOrWhiteSpace(note.Text))
            throw new InvalidOperationException("Enter a reason for flagging this score.");
        int reviewId=row==null?0:(int)row["ReviewId"];
        byte[] revision=row==null?Array.Empty<byte>():(byte[])row["Revision"];
        string verdictText=verdict.Text, noteText=note.Text.Trim();
        await Task.Run(()=>store.Change(op,score.Id,reviewId,revision,verdictText,noteText,actor,preview));
        await LoadRowsAsync();
        if(preview)MessageBox.Show(this,"Review and history writes both rolled back. The grid shows the stored values.");
    }
    private async Task RunAsync(Func<Task> work)
    {
        try { UseWaitCursor=true; foreach(var b in bars)b.Enabled=false; await work(); }
        catch(SqlException ex)
        {
            var message=ex.Number is 2601 or 2627 ? "This score already has a review. Select its row and use Update." :
                $"SQL Server error {ex.Number}: {ex.Message}\nCheck SQL Server Express LocalDB and your Windows account permissions.";
            MessageBox.Show(this,message,"Database");
        }
        catch(Exception ex){MessageBox.Show(this,ex.Message,"Score reviews");}
        finally { if(!IsDisposed){UseWaitCursor=false; foreach(var b in bars)b.Enabled=true;} }
    }
}
