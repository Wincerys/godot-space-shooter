using Godot;

public partial class OptionsMenu : Control
{
	private const string MainMenuScenePath = "res://UI/start_menu/start_menu.tscn";

	private HSlider _masterSlider;
	private HSlider _musicSlider;
	private HSlider _sfxSlider;
	private Label _masterValue;
	private Label _musicValue;
	private Label _sfxValue;
	private CheckBox _fullscreenCheckBox;
	private Button _resetButton;
	private Button _backButton;

	private SettingsManager _settings;
	private AudioManager _audio;

	// Set while pushing saved values into the controls, so the resulting
	// ValueChanged signals don't fire the preview sound or write back.
	private bool _loading;
	private bool _draggingVolume;
	private Timer _previewTimer;

	public override void _Ready()
	{
		string root = "CenterContainer/VBoxContainer/SettingsList";

		_masterSlider = GetNode<HSlider>($"{root}/MasterRow/MasterSlider");
		_musicSlider = GetNode<HSlider>($"{root}/MusicRow/MusicSlider");
		_sfxSlider = GetNode<HSlider>($"{root}/SfxRow/SfxSlider");
		_masterValue = GetNode<Label>($"{root}/MasterRow/MasterValue");
		_musicValue = GetNode<Label>($"{root}/MusicRow/MusicValue");
		_sfxValue = GetNode<Label>($"{root}/SfxRow/SfxValue");
		_fullscreenCheckBox = GetNode<CheckBox>($"{root}/FullscreenRow/FullscreenCheckBox");
		_resetButton = GetNode<Button>("CenterContainer/VBoxContainer/ButtonRow/ResetButton");
		_backButton = GetNode<Button>("CenterContainer/VBoxContainer/ButtonRow/BackButton");

		_settings = GetNodeOrNull<SettingsManager>("/root/SettingsManager");
		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");

		if (_settings == null)
			GD.PushWarning(
				"OptionsMenu: no SettingsManager autoload at /root/SettingsManager -- " +
				"controls will not do anything. Check Project Settings > Globals > Autoload.");

		_masterSlider.ValueChanged += OnMasterChanged;
		_musicSlider.ValueChanged += OnMusicChanged;
		_sfxSlider.ValueChanged += OnSfxChanged;
		_previewTimer = new Timer { OneShot = true, WaitTime = 0.3 };
		AddChild(_previewTimer);
		_previewTimer.Timeout += PreviewVolume;
		foreach (HSlider slider in new[] { _masterSlider, _musicSlider, _sfxSlider })
		{
			slider.DragStarted += () =>
			{
				_draggingVolume = true;
				_previewTimer.Stop();
			};
			slider.DragEnded += changed =>
			{
				_draggingVolume = false;
				_previewTimer.Stop();
				if (changed && slider != _musicSlider) PreviewVolume();
			};
		}
		_fullscreenCheckBox.Toggled += OnFullscreenToggled;
		_resetButton.Pressed += OnResetPressed;
		_backButton.Pressed += OnBackPressed;

		foreach (Control control in new Control[]
			{ _fullscreenCheckBox, _resetButton, _backButton })
		{
			control.FocusEntered += OnControlFocusEntered;
		}

		LoadCurrentSettings();
		_masterSlider.GrabFocus();
	}

	private void LoadCurrentSettings()
	{
		if (_settings == null)
			return;

		_loading = true;
		_previewTimer.Stop();

		_masterSlider.Value = _settings.MasterVolume * 100f;
		_musicSlider.Value = _settings.MusicVolume * 100f;
		_sfxSlider.Value = _settings.SfxVolume * 100f;
		_fullscreenCheckBox.ButtonPressed = _settings.Fullscreen;

		_loading = false;

		RefreshValueLabels();
	}

	private void RefreshValueLabels()
	{
		_masterValue.Text = $"{Mathf.RoundToInt(_masterSlider.Value)}%";
		_musicValue.Text = $"{Mathf.RoundToInt(_musicSlider.Value)}%";
		_sfxValue.Text = $"{Mathf.RoundToInt(_sfxSlider.Value)}%";
		_fullscreenCheckBox.Text = _fullscreenCheckBox.ButtonPressed ? "ON" : "OFF";
	}

	private void OnControlFocusEntered() => _audio?.PlayMenuHover();

	private void OnMasterChanged(double value)
	{
		if (_loading)
			return;

		_settings?.SetMasterVolume((float)value / 100f);
		RefreshValueLabels();
		QueueVolumePreview();
	}

	private void OnMusicChanged(double value)
	{
		if (_loading)
			return;

		_settings?.SetMusicVolume((float)value / 100f);
		// Existing music is the preview; never play an unrelated SFX blip.
		_previewTimer.Stop();
		RefreshValueLabels();
	}

	private void OnSfxChanged(double value)
	{
		if (_loading)
			return;

		_settings?.SetSfxVolume((float)value / 100f);
		RefreshValueLabels();
		QueueVolumePreview();
	}

	private void QueueVolumePreview()
	{
		// Mouse previews happen on release. Keyboard/wheel changes are debounced.
		if (!_draggingVolume) _previewTimer.Start();
	}

	// Play a short blip so the player can hear the level they just set.
	private void PreviewVolume() => _audio?.PlayMenuHover();

	private void OnFullscreenToggled(bool pressed)
	{
		if (_loading)
			return;

		_audio?.PlayMenuSelect();
		_settings?.SetFullscreen(pressed);
		RefreshValueLabels();
	}

	private void OnResetPressed()
	{
		_audio?.PlayMenuSelect();

		if (_settings == null)
			return;

		_settings.SetMasterVolume(SettingsManager.DefaultMasterVolume);
		_settings.SetMusicVolume(SettingsManager.DefaultMusicVolume);
		_settings.SetSfxVolume(SettingsManager.DefaultSfxVolume);
		_settings.SetFullscreen(false);

		LoadCurrentSettings();
	}

	private void OnBackPressed()
	{
		_audio?.PlayMenuSelect();

		// Written once on exit rather than on every slider tick, to avoid
		// hammering the disk while a slider is being dragged.
		_settings?.Save();

		GetTree().ChangeSceneToFile(MainMenuScenePath);
	}
}
