using Godot;

public partial class DeathScreen : Control
{
	private const string MainMenuScenePath = "res://UI/start_menu/start_menu.tscn";
	private const string GameScenePath = "res://scenes/main/main.tscn";

	private Label _finalScoreLabel;
	private Label _newHighScoreLabel;
	private VBoxContainer _nameEntryContainer;
	private LineEdit _nameInput;
	private Button _submitNameButton;
	private Button _skipNameButton;
	private VBoxContainer _menuButtons;
	private Button _playAgainButton;
	private Button _mainMenuButton;

	private ScoreManager _scoreManager;
	private HighScoreManager _highScoreManager;
	private AudioManager _audio;

	private int _finalScore;

	public override void _Ready()
	{
		_finalScoreLabel = GetNode<Label>("CenterContainer/VBoxContainer/FinalScoreLabel");
		_newHighScoreLabel = GetNode<Label>("CenterContainer/VBoxContainer/NewHighScoreLabel");
		_nameEntryContainer = GetNode<VBoxContainer>("CenterContainer/VBoxContainer/NameEntryContainer");
		_nameInput = GetNode<LineEdit>("CenterContainer/VBoxContainer/NameEntryContainer/NameInput");
		_submitNameButton = GetNode<Button>("CenterContainer/VBoxContainer/NameEntryContainer/ButtonRow/SubmitNameButton");
		_skipNameButton = GetNode<Button>("CenterContainer/VBoxContainer/NameEntryContainer/ButtonRow/SkipNameButton");
		_menuButtons = GetNode<VBoxContainer>("CenterContainer/VBoxContainer/MenuButtons");
		_playAgainButton = GetNode<Button>("CenterContainer/VBoxContainer/MenuButtons/PlayAgainButton");
		_mainMenuButton = GetNode<Button>("CenterContainer/VBoxContainer/MenuButtons/MainMenuButton");

		_scoreManager = GetNodeOrNull<ScoreManager>("/root/ScoreManager");
		_highScoreManager = GetNodeOrNull<HighScoreManager>("/root/HighScoreManager");
		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");

		_finalScore = _scoreManager?.Score ?? 0;
		_finalScoreLabel.Text = $"SCORE {_finalScore:D6}";

		_submitNameButton.Pressed += OnSubmitName;
		_skipNameButton.Pressed += OnSkipName;
		_playAgainButton.Pressed += OnPlayAgain;
		_mainMenuButton.Pressed += OnMainMenu;

		foreach (var button in new[] { _submitNameButton, _skipNameButton, _playAgainButton, _mainMenuButton })
			button.FocusEntered += OnButtonFocusEntered;

		_audio?.PlayGameOver();

		// Level/boss music would otherwise keep running under the game
		// over screen. PlayMenuMusic also stops any boss stems.
		GetNodeOrNull<MusicManager>("/root/MusicManager")?.PlayMenuMusic();

		bool qualifies = _highScoreManager != null && _highScoreManager.IsHighScore(_finalScore);

		if (qualifies)
		{
			_audio?.PlayHighScoreAchieved();

			_newHighScoreLabel.Visible = true;
			_nameEntryContainer.Visible = true;
			_menuButtons.Visible = false;
			_nameInput.GrabFocus();
		}
		else
		{
			_newHighScoreLabel.Visible = false;
			_nameEntryContainer.Visible = false;
			_menuButtons.Visible = true;
			_playAgainButton.GrabFocus();
		}
	}

	private void OnButtonFocusEntered() => _audio?.PlayMenuHover();

	private void OnSubmitName()
	{
		_audio?.PlayMenuSelect();

		string entered = _nameInput.Text.Trim();
		string playerName = entered.Length > 0 ? entered : "PLAYER";

		_highScoreManager?.AddScore(playerName, _finalScore);
		ShowMenuButtons();
	}

	private void OnSkipName()
	{
		_audio?.PlayMenuSelect();
		ShowMenuButtons();
	}

	private void ShowMenuButtons()
	{
		_newHighScoreLabel.Visible = false;
		_nameEntryContainer.Visible = false;
		_menuButtons.Visible = true;
		_playAgainButton.GrabFocus();
	}

	private void OnPlayAgain()
	{
		_audio?.PlayMenuSelect();
		_scoreManager?.ResetScore();

		GetNodeOrNull<MusicManager>("/root/MusicManager")?.PlayLevelMusic(1);

		GetTree().ChangeSceneToFile(GameScenePath);
	}

	private void OnMainMenu()
	{
		_audio?.PlayMenuSelect();
		_scoreManager?.ResetScore();
		GetTree().ChangeSceneToFile(MainMenuScenePath);
	}
}
