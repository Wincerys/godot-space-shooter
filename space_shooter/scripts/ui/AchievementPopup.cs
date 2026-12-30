using Godot;
using System.Collections.Generic;

// Unlock toast. Lives inside the AchievementManager scene so it appears
// over any scene without needing to be added to each one.
//
// Unlocks are queued rather than shown immediately: several can fire on
// the same frame (clearing the boss stage unlocks three at once), and
// overlapping toasts would be unreadable.
public partial class AchievementPopup : Control
{
	private const float SlideDistance = 400f;
	private const float SlideDuration = 0.4f;
	private const float HoldDuration = 2.6f;

	private Label _titleLabel;
	private Label _nameLabel;
	private Panel _panel;

	private readonly Queue<(string Name, string Description)> _pending = new();
	private bool _showing;
	private float _restingX;

	public override void _Ready()
	{
		_panel = GetNode<Panel>("Panel");
		_titleLabel = GetNode<Label>("Panel/MarginContainer/VBoxContainer/TitleLabel");
		_nameLabel = GetNode<Label>("Panel/MarginContainer/VBoxContainer/NameLabel");

		_restingX = _panel.Position.X;
		_panel.Position = new Vector2(_restingX + SlideDistance, _panel.Position.Y);
		_panel.Modulate = new Color(1, 1, 1, 0);

		var manager = GetNodeOrNull<AchievementManager>("/root/AchievementManager");

		if (manager != null)
			manager.AchievementUnlocked += OnAchievementUnlocked;
		else
			GD.PushWarning("AchievementPopup: no AchievementManager autoload found.");
	}

	private void OnAchievementUnlocked(string id, string name, string description)
	{
		_pending.Enqueue((name, description));

		if (!_showing)
			ShowNext();
	}

	private void ShowNext()
	{
		if (_pending.Count == 0)
		{
			_showing = false;
			return;
		}

		_showing = true;
		(string name, string description) = _pending.Dequeue();

		_titleLabel.Text = "ACHIEVEMENT UNLOCKED";
		_nameLabel.Text = name;

		_panel.Position = new Vector2(_restingX + SlideDistance, _panel.Position.Y);
		_panel.Modulate = new Color(1, 1, 1, 0);

		Tween tween = CreateTween();
		tween.SetPauseMode(Tween.TweenPauseMode.Process);

		tween.TweenProperty(_panel, "position:x", _restingX, SlideDuration)
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		tween.Parallel().TweenProperty(_panel, "modulate:a", 1f, SlideDuration);

		tween.TweenInterval(HoldDuration);

		tween.TweenProperty(_panel, "position:x", _restingX + SlideDistance, SlideDuration);
		tween.Parallel().TweenProperty(_panel, "modulate:a", 0f, SlideDuration);

		tween.TweenCallback(Callable.From(ShowNext));
	}
}