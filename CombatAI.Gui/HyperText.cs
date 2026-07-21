using UnityEngine;

namespace CombatAI.Gui;

public class HyperText
{
	public Listing_Collapsible collapsible;

	public HyperTextDef def;

	public HyperText(HyperTextDef def, bool allowScrolling = true)
	{
		this.def = def;
		collapsible = new Listing_Collapsible(expanded: false, allowScrolling);
		collapsible.CollapsibleBGColor = new Color(0f, 0f, 0f, 0f);
		collapsible.CollapsibleBGBorderColor = new Color(0f, 0f, 0f, 0f);
	}

	public void Draw(Rect rect)
	{
		collapsible.Expanded = true;
		collapsible.Begin(rect, "", drawInfo: false, drawIcon: false, hightlightIfMouseOver: false);
		def.DrawParts(collapsible);
		collapsible.End(ref rect);
	}
}
