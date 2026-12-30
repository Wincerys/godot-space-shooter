using Godot;

public class RusherSpawner
{
	private readonly Node2D _parent;
	private readonly PackedScene _rusherScene;
	private readonly RandomNumberGenerator _random;

	public RusherSpawner(Node2D parent, RandomNumberGenerator random)
	{
		_parent = parent;
		_random = random;

		_rusherScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/enemy/Rusher.tscn"
		);
	}

	public void Spawn(int formation)
	{
		bool fromTop = _random.Randf() > 0.5f;
		Vector2 direction = fromTop ? Vector2.Down : Vector2.Up;

		switch (formation)
		{
			case 0:
				SpawnAcross(fromTop, direction);
				break;

			case 1:
				SpawnDiagonal(fromTop, direction);
				break;

			case 2:
				SpawnSplit(fromTop, direction);
				break;

			case 3:
				SpawnDiamond(fromTop, direction);
				break;

			default:
				SpawnAcross(fromTop, direction);
				break;
		}
	}

	// Five across
	private void SpawnAcross(bool fromTop, Vector2 direction)
	{
		float y = fromTop ? -60f : 780f;

		float[] xPositions =
		{
			64f, 272f, 480f, 688f, 896f
		};

		foreach (float x in xPositions)
			SpawnRusher(new Vector2(x, y), direction);
	}

	// Diagonal
	private void SpawnDiagonal(bool fromTop, Vector2 direction)
	{
		float startY = fromTop ? -40f : 760f;
		float yDirection = fromTop ? -1f : 1f;

		float[] xPositions =
		{
			64f, 272f, 480f, 688f, 896f
		};

		for (int i = 0; i < xPositions.Length; i++)
		{
			float y = startY + i * 45f * yDirection;
			SpawnRusher(new Vector2(xPositions[i], y), direction);
		}
	}

	// Two left, two right
	private void SpawnSplit(bool fromTop, Vector2 direction)
	{
		float y = fromTop ? -60f : 780f;

		float[] xPositions =
		{
			64f, 272f, 688f, 896f
		};

		foreach (float x in xPositions)
			SpawnRusher(new Vector2(x, y), direction);
	}

	// Diamond
	private void SpawnDiamond(bool fromTop, Vector2 direction)
	{
		float startY = fromTop ? -50f : 770f;
		float yDirection = fromTop ? -1f : 1f;

		float centerX = _random.RandfRange(174f, 786f);
		SpawnRusher(new Vector2(centerX, startY), direction);
		SpawnRusher(new Vector2(centerX - 110f, startY + 55f * yDirection), direction);
		SpawnRusher(new Vector2(centerX + 110f, startY + 55f * yDirection), direction);
		SpawnRusher(new Vector2(centerX, startY + 110f * yDirection), direction);
	}

	private void SpawnRusher(Vector2 position, Vector2 direction)
	{
		Rusher rusher = _rusherScene.Instantiate<Rusher>();

		rusher.Position = position;
		rusher.Setup(direction);

		_parent.AddChild(rusher);
	}
}
