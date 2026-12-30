using Godot;

// Pause overlay. Add as a child of the gameplay scene.
//
// The node's ProcessMode is Always (set in the scene) so it keeps
// running while the rest of the tree is paused -- without that it would
// freeze along with everything else and could never unpause itself.
public partial class PauseMenu : CanvasLayer
{
	private const string MainMenuScenePath = "res://UI/start_menu/start_menu.tscn";
	private const string GameScenePath = "res://scenes/main/main.tscn";

	private Control _root;
	private Button _resumeButton;
	private Button _restartButton;
	private Button _mainMenuButton;
	private Button _quitButton;

	private AudioManager _audio;

	public bool IsPaused => GetTree().Paused;

	public override void _Ready()
	{
		_root = GetNode<Control>("PauseRoot");
		_resumeButton = GetNode<Button>("PauseRoot/CenterContainer/VBoxContainer/ResumeButton");
		_restartButton = GetNode<Button>("PauseRoot/CenterContainer/VBoxContainer/RestartButton");
		_mainMenuButton = GetNode<Button>("PauseRoot/CenterContainer/VBoxContainer/MainMenuButton");
		_quitButton = GetNode<Button>("PauseRoot/CenterContainer/VBoxContainer/QuitButton");

		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");

		_resumeButton.Pressed += Resume;
		_restartButton.Pressed += OnRestart;
		_mainMenuButton.Pressed += OnMainMenu;
		_quitButton.Pressed += OnQuit;

		foreach (var button in new[] { _resumeButton, _restartButton, _mainMenuButton, _quitButton })
			button.FocusEntered += OnButtonFocusEntered;

		_root.Visible = false;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		// "pause" if the project defines it, otherwise Esc via ui_cancel.
		bool pausePressed =
			(InputMap.HasAction("pause") && @event.IsActionPressed("pause")) ||
			(!InputMap.HasAction("pause") && @event.IsActionPressed("ui_cancel"));

		if (!pausePressed)
			return;

		if (IsPaused)
			Resume();
		else
			Pause();

		// Stop the same press also reaching a focused button.
		GetViewport().SetInputAsHandled();
	}

	public void Pause()
	{
		GetTree().Paused = true;
		_root.Visible = true;
		_resumeButton.GrabFocus();
		_audio?.PlayMenuSelect();
	}

	public void Resume()
	{
		GetTree().Paused = false;
		_root.Visible = false;
		_audio?.PlayMenuSelect();
	}

	private void OnButtonFocusEntered() => _audio?.PlayMenuHover();

	// Unpause before every scene change: GetTree().Paused survives a
	// scene swap, so leaving it set would load the next scene frozen.
	private void OnRestart()
	{
		_audio?.PlayMenuSelect();
		GetTree().Paused = false;

		GetNodeOrNull<ScoreManager>("/root/ScoreManager")?.ResetScore();
		GetTree().ChangeSceneToFile(GameScenePath);
	}

	private void OnMainMenu()
	{
		_audio?.PlayMenuSelect();
		GetTree().Paused = false;

		GetNodeOrNull<ScoreManager>("/root/ScoreManager")?.ResetScore();
		GetNodeOrNull<MusicManager>("/root/MusicManager")?.PlayMenuMusic();
		GetTree().ChangeSceneToFile(MainMenuScenePath);
	}

	private void OnQuit()
	{
		_audio?.PlayMenuSelect();
		GetTree().Paused = false;
		GetTree().Quit();
	}
}