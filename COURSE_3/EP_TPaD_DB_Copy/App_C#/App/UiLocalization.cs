namespace LP_PopovD_App
{
    // Localize display strings only. ComboBox Items, database status, IDs,
    // tenant names and editable TextBox.Text remain unchanged.
    internal static class UiLocalization
    {
        internal static readonly object RawValue=new();
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control,object> Bound=new();
        internal static void Apply(Control root)
        {
            if(Bound.TryGetValue(root,out _))return;
            Bound.Add(root,new object());
            if(root is (Label or CheckBox or GroupBox)&&!ReferenceEquals(root.Tag,RawValue))
            {
                bool updating=false;
                void Translate()
                {
                    if(updating)return;
                    string text=UiLanguage.T(root.Text);
                    if(text==root.Text)return;
                    updating=true;try{root.Text=text;}finally{updating=false;}
                }
                root.TextChanged+=(_,_)=>Translate();Translate();
            }
            if(root is TextBox edit)
                edit.PlaceholderText=UiLanguage.T(edit.PlaceholderText);
            if(root is ComboBox choice)
            {
                choice.FormattingEnabled=true;
                choice.Format+=(_,e)=>{if(e.ListItem is string raw)e.Value=UiLanguage.T(raw);};
            }
            if(root is DataGridView grid)
                foreach(DataGridViewColumn column in grid.Columns)column.HeaderText=UiLanguage.T(column.HeaderText);
            foreach(Control child in root.Controls)Apply(child);
            root.ControlAdded+=(_,e)=>{if(e.Control!=null)Apply(e.Control);};
        }
    }
}
