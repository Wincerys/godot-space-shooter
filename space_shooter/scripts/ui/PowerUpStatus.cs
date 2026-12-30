using Godot;

// In-run list of everything currently active, sitting above the weapon
// level readout on the right.
//
// Reads the codex's per-run tallies rather than the player's internals,
// so it needs nothing exposed from Player or PlayerWeapons. Rows appear
// as power-ups are collected and clear when a new run begins.
public partial class PowerUpStatus : CanvasLayer
{
	private VBoxContainer _list;
	private PowerUpCodex _codex;

	public override void _Ready()
	{
		_list = GetNode<VBoxContainer>("StatusRoot/List");

		_codex = GetNodeOrNull<PowerUpCodex>("/root/PowerUpCodex");

		if (_codex == null)
		{
			GD.PushWarning("PowerUpStatus: no PowerUpCodex autoload -- panel will stay empty.");
			return;
		}

		_codex.PowerUpCollected += OnPowerUpCollected;
		_codex.RunReset += Refresh;

		Refresh();
	}

	public override void _ExitTree()
	{
		if (_codex == null || !IsInstanceValid(_codex))
			return;

		_codex.PowerUpCollected -= OnPowerUpCollected;
		_codex.RunReset -= Refresh;
	}

	private void OnPowerUpCollected(int type) => Refresh();

	private void Refresh()
	{
		foreach (Node child in _list.GetChildren())
			child.QueueFree();

		if (_codex == null)
			return;

		foreach (PowerUpCodex.Entry entry in PowerUpCodex.AllEntries)
		{
			int count = _codex.RunCount(entry.Type);

			if (count <= 0)
				continue;

			// One-shot pickups (score, shield, extra life) are events
			// rather than states -- listing them as active would be
			// misleading, so only persistent upgrades appear.
			if (!entry.Stacks && entry.Type is PowerUpType.Shield
				or PowerUpType.Score or PowerUpType.Life
				or PowerUpType.Invulnerability or PowerUpType.Dive)
			{
				continue;
			}

			var label = new Label
			{
				Text = entry.Stacks && count > 1
					? $"{entry.ShortLabel} x{count}"
					: entry.ShortLabel,
				HorizontalAlignment = HorizontalAlignment.Right,
				Modulate = new Color(0.75f, 0.9f, 1f)
			};

			label.AddThemeFontSizeOverride("font_size", 8);
			label.MouseFilter = Control.MouseFilterEnum.Ignore;

			_list.AddChild(label);
		}
	}
}