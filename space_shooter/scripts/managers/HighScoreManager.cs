using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

public partial class HighScoreManager : Node
{
	private const int MaxEntries = 15;
	private const string SavePath = "user://highscores.json";

	private List<HighScoreEntry> _scores = new();

	public IReadOnlyList<HighScoreEntry> Scores => _scores;

	public override void _Ready()
	{
		LoadScores();
	}

	// True if this score would place anywhere in the top 15 --
	// either the board isn't full yet, or it beats the current lowest entry.
	public bool IsHighScore(int score)
	{
		if (_scores.Count < MaxEntries)
			return true;

		return score > _scores[^1].Score;
	}

	public void AddScore(string playerName, int score)
	{
		_scores.Add(new HighScoreEntry { Name = playerName, Score = score });
		_scores = _scores
			.OrderByDescending(entry => entry.Score)
			.Take(MaxEntries)
			.ToList();

		SaveScores();
	}

	private void LoadScores()
	{
		if (!FileAccess.FileExists(SavePath))
			return;

		using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
		string json = file.GetAsText();

		try
		{
			var loaded = JsonSerializer.Deserialize<List<HighScoreEntry>>(json);
			if (loaded != null)
				_scores = loaded;
		}
		catch (JsonException e)
		{
			GD.PushWarning($"HighScoreManager: failed to parse save file -- {e.Message}");
		}
	}

	private void SaveScores()
	{
		using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
		file.StoreString(JsonSerializer.Serialize(_scores));
	}
}
