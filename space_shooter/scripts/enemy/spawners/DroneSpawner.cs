using Godot;

public class DroneSpawner
{
	private readonly Node2D _parent;
	private readonly PackedScene _droneScene;
	private readonly RandomNumberGenerator _random;

	public DroneSpawner(Node2D parent, RandomNumberGenerator random)
	{
		_parent = parent;
		_random = random;

		_droneScene = ResourceLoader.Load<PackedScene>(
            "res://scenes/enemy/drone.tscn"
		);
	}

	public void Spawn(int formation)
	{
		switch (formation)
		{
			case 0:
				SpawnWave(64f);
				break;

			case 1:
				SpawnWave(480f);
				break;

			case 2:
				SpawnWave(896f);
				break;

			default:
				SpawnWave(_random.RandfRange(64f, 896f));
				break;
		}
	}

	public void SpawnSmallWave() => SpawnWave(_random.RandfRange(64f, 896f), 2);

	private void SpawnWave(float startX, int count = 0)
	{
		int droneCount = count > 0 ? count : _random.RandiRange(3, 5);
		float verticalSpacing = 45f;

		for (int i = 0; i < droneCount; i++)
		{
			Drone drone = _droneScene.Instantiate<Drone>();

			drone.Position = new Vector2(
				startX,
				-60f - i * verticalSpacing
			);

			drone.Setup(i * 1.1f);

			_parent.AddChild(drone);
		}
	}
}
