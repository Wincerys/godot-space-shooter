using Godot;

public partial class AchievementsMenu : Control
{
	private const string MainMenuScenePath = "res://UI/start_menu/start_menu.tscn";

	// Held-key scroll speed in pixels per second, and how far one page
	// key jumps as a fraction of the visible area.
	private const float ScrollSpeed = 520f;
	private const float PageFraction = 0.9f;

	private ScrollContainer _scroll;
	private VBoxContainer _listContainer;

	// ScrollVertical is an int, so fractional movement is accumulated
	// here instead of being truncated away every frame.
	private float _scrollRemainder;

	// Reset needs confirming; the prompt reverts if left alone.
	private const float ResetConfirmWindow = 3f;
	private bool _awaitingResetConfirm;
	private float _resetConfirmTimer;
	private Label _progressLabel;
	private Button _resetButton;
	private Button _backButton;
	private AudioManager _audio;

	public override void _Ready()
	{
		_scroll = GetNode<ScrollContainer>("CenterContainer/VBoxContainer/ScrollContainer");
		_listContainer = GetNode<VBoxContainer>(
			"CenterContainer/VBoxContainer/ScrollContainer/ListContainer");
		_progressLabel = GetNode<Label>("CenterContainer/VBoxContainer/ProgressLabel");
		_resetButton = GetNode<Button>("CenterContainer/VBoxContainer/ButtonRow/ResetButton");
		_backButton = GetNode<Button>("CenterContainer/VBoxContainer/ButtonRow/BackButton");

		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");

		_backButton.Pressed += OnBackPressed;
		_resetButton.Pressed += OnResetPressed;

		foreach (Button button in new[] { _resetButton, _backButton })
			button.FocusEntered += OnButtonFocusEntered;

		_backButton.GrabFocus();

		Populate();
	}

	private void Populate()
	{
		var manager = GetNodeOrNull<AchievementManager>("/root/AchievementManager");

		if (manager == null)
		{
			GD.PushWarning("AchievementsMenu: no AchievementManager autoload found.");
			_progressLabel.Text = "UNAVAILABLE";
			return;
		}

		_progressLabel.Text = $"{manager.UnlockedCount} / {manager.Achievements.Count} UNLOCKED";

		foreach (Achievement achievement in manager.Achievements)
		{
			var row = new VBoxContainer();
			row.AddThemeConstantOverride("separation", 0);

			// Hidden achievements stay masked until earned, so the list
			// doesn't spoil stages the player hasn't reached.
			bool masked = achievement.Hidden && !achievement.Unlocked;

			var nameLabel = new Label
			{
				Text = achievement.Unlocked
					? $"[✓] {achievement.Name}"
					: masked ? "[ ] ???" : $"[ ] {achievement.Name}",
				Modulate = achievement.Unlocked
					? new Color(1f, 0.9f, 0.4f)
					: new Color(0.5f, 0.55f, 0.65f)
			};
			nameLabel.AddThemeFontSizeOverride("font_size", 16);

			var descriptionLabel = new Label
			{
				Text = masked ? "    Hidden achievement." : $"    {achievement.Description}",
				Modulate = achievement.Unlocked
					? new Color(0.75f, 0.85f, 1f)
					: new Color(0.4f, 0.45f, 0.55f)
			};
			descriptionLabel.AddThemeFontSizeOverride("font_size", 12);

			row.AddChild(nameLabel);
			row.AddChild(descriptionLabel);
			_listContainer.AddChild(row);
		}
	}

	// Up/Down scroll the list while held. There is only one button on
	// this screen, so the arrow keys are free to drive the list rather
	// than focus navigation.
	public override void _Process(double delta)
	{
		if (_awaitingResetConfirm)
		{
			_resetConfirmTimer -= (float)delta;

			if (_resetConfirmTimer <= 0f)
				CancelResetConfirm();
		}

		float direction = Input.GetAxis("ui_up", "ui_down");

		if (Mathf.IsZeroApprox(direction))
		{
			_scrollRemainder = 0f;
			return;
		}

		_scrollRemainder += direction * ScrollSpeed * (float)delta;

		int whole = Mathf.RoundToInt(_scrollRemainder);

		if (whole == 0)
			return;

		_scrollRemainder -= whole;
		ScrollBy(whole);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true, Echo: false } key)
			return;

		int page = Mathf.RoundToInt(_scroll.Size.Y * PageFraction);

		switch (key.Keycode)
		{
			case Key.Pageup:
				ScrollBy(-page);
				break;

			case Key.Pagedown:
				ScrollBy(page);
				break;

			case Key.Home:
				ScrollBy(-MaxScroll());
				break;

			case Key.End:
				ScrollBy(MaxScroll());
				break;

			default:
				return;
		}

		GetViewport().SetInputAsHandled();
	}

	private void ScrollBy(int amount) =>
		_scroll.ScrollVertical = Mathf.Clamp(_scroll.ScrollVertical + amount, 0, MaxScroll());

	// Total scrollable distance: content height minus the visible window.
	private int MaxScroll() =>
		Mathf.Max(0, Mathf.RoundToInt(_listContainer.Size.Y - _scroll.Size.Y));

	private void OnButtonFocusEntered() => _audio?.PlayMenuHover();

	// Two-step, because wiping progress on a single stray click would be
	// infuriating. The second press within the window confirms.
	private void OnResetPressed()
	{
		_audio?.PlayMenuSelect();

		if (!_awaitingResetConfirm)
		{
			_awaitingResetConfirm = true;
			_resetButton.Text = "CONFIRM RESET?";
			_resetButton.Modulate = new Color(1f, 0.45f, 0.35f);
			_resetConfirmTimer = ResetConfirmWindow;
			return;
		}

		GetNodeOrNull<AchievementManager>("/root/AchievementManager")?.ResetAll();
		CancelResetConfirm();

		// Rebuild the list so it reflects the wipe immediately.
		foreach (Node child in _listContainer.GetChildren())
			child.QueueFree();

		Populate();
	}

	private void CancelResetConfirm()
	{
		_awaitingResetConfirm = false;
		_resetConfirmTimer = 0f;
		_resetButton.Text = "RESET";
		_resetButton.Modulate = Colors.White;
	}

	private void OnBackPressed()
	{
		_audio?.PlayMenuSelect();
		GetTree().ChangeSceneToFile(MainMenuScenePath);
	}
}