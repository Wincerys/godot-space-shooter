using Godot;

public partial class StartMenu : Control
{
	private const string GameScenePath = "res://scenes/main/main.tscn";
	private const string HighScoresScenePath = "res://UI/high_scores/high_scores.tscn";
	private const string OptionsScenePath = "res://UI/options/options.tscn";
	private const string AchievementsScenePath = "res://UI/achievements/achievements.tscn";
	private const string PowerIndexScenePath = "res://UI/powerups/powerindex.tscn";
	private const double BlinkInterval = 0.5;

	private Button _startButton;
	private Button _optionsButton;
	private Button _highScoresButton;
	private Button _achievementsButton;
	private Button _powerIndexButton;
	private Button _quitButton;
	private Label _pressStartLabel;
	private AudioManager _audio;

	private double _blinkTime;

	public override void _Ready()
	{
		_startButton = GetNode<Button>("CenterContainer/VBoxContainer/MenuContainer/StartButton");
		_optionsButton = GetNode<Button>("CenterContainer/VBoxContainer/MenuContainer/OptionsButton");
		_highScoresButton = GetNode<Button>("CenterContainer/VBoxContainer/MenuContainer/HighScoresButton");
		// GetNodeOrNull, not GetNode: these two buttons have to be added
		// to start_menu.tscn by hand, and a throw here would take the
		// entire menu down rather than just omitting one option.
		_achievementsButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/MenuContainer/AchievementsButton");
		_powerIndexButton = GetNodeOrNull<Button>("CenterContainer/VBoxContainer/MenuContainer/PowerIndexButton");

		if (_achievementsButton == null)
			GD.PushWarning("StartMenu: no AchievementsButton in MenuContainer -- add it to start_menu.tscn.");

		if (_powerIndexButton == null)
			GD.PushWarning("StartMenu: no PowerIndexButton in MenuContainer -- add it to start_menu.tscn.");
		_quitButton = GetNode<Button>("CenterContainer/VBoxContainer/MenuContainer/QuitButton");
		_pressStartLabel = GetNode<Label>("CenterContainer/VBoxContainer/PressStartLabel");
		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");

		_startButton.Pressed += OnStartPressed;
		_optionsButton.Pressed += OnOptionsPressed;
		_highScoresButton.Pressed += OnHighScoresPressed;
		if (_achievementsButton != null)
			_achievementsButton.Pressed += OnAchievementsPressed;

		if (_powerIndexButton != null)
			_powerIndexButton.Pressed += OnPowerIndexPressed;
		_quitButton.Pressed += OnQuitPressed;

		foreach (var button in new[]
			{ _startButton, _optionsButton, _highScoresButton,
			  _achievementsButton, _powerIndexButton, _quitButton })
		{
			if (button != null)
				button.FocusEntered += OnButtonFocusEntered;
		}

		_startButton.GrabFocus();

		GetNodeOrNull<MusicManager>("/root/MusicManager")?.PlayMenuMusic();
	}

	public override void _Process(double delta)
	{
		// Classic arcade "PRESS FIRE TO START" blink. Toggling Modulate
		// alpha (not Visible) keeps the label's layout space reserved,
		// so the rest of the menu doesn't reflow when it blinks off.
		_blinkTime += delta;
		if (_blinkTime >= BlinkInterval)
		{
			_blinkTime = 0.0;
			bool isShown = _pressStartLabel.Modulate.A > 0.5f;
			_pressStartLabel.Modulate = new Color(1, 1, 1, isShown ? 0f : 1f);
		}
	}

	private void OnButtonFocusEntered() => _audio?.PlayMenuHover();

	private void OnStartPressed()
	{
		_audio?.PlayMenuSelect();

		// Crossfade out of the menu track into level 1's music. Once
		// LevelManager drives music per level, it can call
		// PlayLevelMusic(CurrentLevel) on each change and this still
		// works -- repeat calls for an already-playing track are ignored.
		GetNodeOrNull<MusicManager>("/root/MusicManager")?.PlayLevelMusic(1);

		GetTree().ChangeSceneToFile(GameScenePath);
	}

	private void OnOptionsPressed()
	{
		_audio?.PlayMenuSelect();
		GetTree().ChangeSceneToFile(OptionsScenePath);
	}

	private void OnHighScoresPressed()
	{
		_audio?.PlayMenuSelect();
		GetTree().ChangeSceneToFile(HighScoresScenePath);
	}

	private void OnAchievementsPressed()
	{
		_audio?.PlayMenuSelect();
		GetTree().ChangeSceneToFile(AchievementsScenePath);
	}

	private void OnPowerIndexPressed()
	{
		_audio?.PlayMenuSelect();
		GetTree().ChangeSceneToFile(PowerIndexScenePath);
	}

	private void OnQuitPressed()
	{
		_audio?.PlayMenuSelect();
		GetTree().Quit();
	}
}
