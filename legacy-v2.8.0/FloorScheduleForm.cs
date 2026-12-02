using System.Globalization;
using System.Windows.Forms;
namespace StruturaTerreno;

internal sealed class FloorScheduleForm : Form
{
    private readonly DataGridView grid = new() { Dock=DockStyle.Fill, AllowUserToAddRows=true, AllowUserToDeleteRows=true, AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible=false };
    public List<FloorAreaData> Result { get; private set; } = new();
    public FloorScheduleForm(List<FloorAreaData> source,int floors)
    {
        Text="Memorial — áreas e recuos por pavimento"; Width=1200; Height=620; StartPosition=FormStartPosition.CenterParent;
        var info=new Label { Dock=DockStyle.Top, Height=55, Text="1 = térreo; 2 = pavimento seguinte. Subsolos: 0, -1 etc. Áreas em m²; recuos em m.\nInforme todos os pavimentos. Área computável exclui apenas áreas amparadas pela legislação. Recuo vazio = não informado; 0 = recuo nulo." };
        var bar=new FlowLayoutPanel { Dock=DockStyle.Bottom, Height=50, FlowDirection=FlowDirection.RightToLeft };
        var save=new Button{Text="Usar estes dados",Width=160,Height=35}; save.Click+=(_,_)=>Save(); bar.Controls.Add(save);
        var clear=new Button{Text="Remover detalhamento",Width=175,Height=35}; clear.Click+=(_,_)=>{ Result=new();DialogResult=DialogResult.OK;Close(); };bar.Controls.Add(clear);
        Controls.Add(grid);Controls.Add(info);Controls.Add(bar);
        foreach(var header in new[]{"Pavimento","Descrição","Construída (m²)","Computável (m²)","Projeção (m²)","Frente (m)","Lateral mín. (m)","Fundos (m)"}) grid.Columns.Add("c"+grid.Columns.Count,header);
        if(source.Count==0) for(int i=1;i<=floors;i++) grid.Rows.Add(i,i==1?"Térreo":"Pavimento "+i,"","","","","","");
        else foreach(var f in source) grid.Rows.Add(f.Number,f.Description,N(f.BuiltAreaSqM),N(f.ComputableAreaSqM),N(f.ProjectionAreaSqM),N(f.FrontSetbackMeters),N(f.LateralSetbackMeters),N(f.RearSetbackMeters));
    }
    private static string N(double? v)=>v?.ToString(CultureInfo.InvariantCulture) ?? "";
    private static double? Read(object? value,bool optional)
    {
        string s=Convert.ToString(value)?.Trim()??"";
        if(s==""&&optional) return null;
        if(!double.TryParse(s.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double d)||!double.IsFinite(d)||d<0) throw new InvalidOperationException("Informe áreas numéricas não negativas. Recuos podem ficar vazios.");
        return d;
    }
    private void Save()
    {
        try
        {
            grid.EndEdit(); var list=new List<FloorAreaData>();
            foreach(DataGridViewRow row in grid.Rows)
            {
                if(row.IsNewRow)continue;
                if(!int.TryParse(Convert.ToString(row.Cells[0].Value),out int n)) throw new InvalidOperationException("Número de pavimento inválido.");
                list.Add(new FloorAreaData{Number=n,Description=Convert.ToString(row.Cells[1].Value)??"",BuiltAreaSqM=Read(row.Cells[2].Value,false)!.Value,ComputableAreaSqM=Read(row.Cells[3].Value,false)!.Value,ProjectionAreaSqM=Read(row.Cells[4].Value,false)!.Value,FrontSetbackMeters=Read(row.Cells[5].Value,true),LateralSetbackMeters=Read(row.Cells[6].Value,true),RearSetbackMeters=Read(row.Cells[7].Value,true)});
            }
            if(list.Select(f=>f.Number).Distinct().Count()!=list.Count || list.Any(f=>f.ComputableAreaSqM>f.BuiltAreaSqM+.01)) throw new InvalidOperationException("Há pavimento repetido ou área computável maior que a construída.");
            Result=list;DialogResult=DialogResult.OK;Close();
        }
        catch(Exception ex){MessageBox.Show(ex.Message,"STRUTURA",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
}
