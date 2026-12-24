using Godot;

[GlobalClass]
public partial class EditorTab : Control
{
    protected SimManager simManager;
    protected SelectionManager selectionManager;

    public override void _Ready()
    {
        simManager = GetTree().Root.GetNode<SimManager>("Game/SimManager");
        selectionManager = GetTree().Root.GetNode<SelectionManager>("Game/SelectionManager");
    }
}
