namespace CombatAI.Gui;

public static class HyperTextMaker
{
	public static HyperText Make(HyperTextDef def, bool allowScrolling = true)
	{
		return new HyperText(def, allowScrolling);
	}
}
