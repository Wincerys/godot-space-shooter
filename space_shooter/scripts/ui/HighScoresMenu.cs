using Godot;

public partial class HighScoresMenu : Control
{
	private const string MainMenuScenePath = "res://UI/start_menu/start_menu.tscn";
	private const int SlotsShown = 15;

	private VBoxContainer _listContainer;
	private Button _backButton;
	private AudioManager _audio;

	public override void _Ready()
	{
		_listContainer = GetNode<VBoxContainer>("CenterContainer/VBoxContainer/ListContainer");
		_backButton = GetNode<Button>("CenterContainer/VBoxContainer/BackButton");
		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");

		_backButton.Pressed += OnBackPressed;
		_backButton.FocusEntered += OnButtonFocusEntered;
		_backButton.GrabFocus();

		PopulateList();
	}

	private void PopulateList()
	{
		var highScoreManager = GetNodeOrNull<HighScoreManager>("/root/HighScoreManager");
		var scores = highScoreManager?.Scores;

		for (int i = 0; i < SlotsShown; i++)
		{
			var row = new Label
			{
				HorizontalAlignment = HorizontalAlignment.Left
			};

			if (scores != null && i < scores.Count)
			{
				var entry = scores[i];
				row.Text = $"{i + 1,2}.  {entry.Name,-10} {entry.Score:D6}";
			}
			else
			{
				row.Text = $"{i + 1,2}.  ----------  ------";
			}

			_listContainer.AddChild(row);
		}
	}

	private void OnButtonFocusEntered() => _audio?.PlayMenuHover();

	private void OnBackPressed()
	{
		_audio?.PlayMenuSelect();
		GetTree().ChangeSceneToFile(MainMenuScenePath);
	}
}
