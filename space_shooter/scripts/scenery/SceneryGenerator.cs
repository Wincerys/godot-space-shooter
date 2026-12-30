using Godot;

public partial class SceneryGenerator : Node2D
{
	private const int TileSize = 32;
	private const int TileCrop = 1;
	private const int CroppedTileSize = TileSize - TileCrop * 2;

	private const float TileScale = 1.5f;
	private const float CroppedTileScale = TileScale * TileSize / CroppedTileSize;
	private const float WorldTileSize = TileSize * TileScale;

	private const float ScreenWidth = 960f;
	private const float ScreenHeight = 720f;
	private const float ScrollSpeed = 20f;

	private Texture2D _blocksTexture;
	private readonly RandomNumberGenerator _random = new();

	private float _leftSpawnTimer;
	private float _rightSpawnTimer;
	private float _middleSpawnTimer;

	// When false, no new rock formations spawn. Existing ones keep
	// drifting off the bottom, so open space empties out gradually.
	public bool Generating { get; private set; } = true;

	public void SetGenerating(bool generating) => Generating = generating;

	// Tile data
	private static readonly TileRef[] Row43Left = Tiles(43, 3);
	private static readonly TileRef[] Row43Middle = Tiles(43, 1, 4, 5, 6, 7);
	private static readonly HorizontalStamp Row43Right = Stamp(43, 9, 10);
	private static readonly TileRef[] Row43BlackRight = Tiles(43, 8);
	private static readonly TileRef[] Row43LooseBlack = Tiles(43, 2);
	private static readonly TileRef[] Row43BlackLeft = Tiles(43, 0);

	private static readonly TileRef[] Row44Left = Tiles(44, 4);
	private static readonly TileRef[] Row44Middle = Tiles(44, 1, 5, 6, 9);
	private static readonly TileRef[] Row44Right = Tiles(44, 10);
	private static readonly HorizontalStamp Row44Black = Stamp(44, 7, 8);

	private static readonly TileRef[] Row45Left = Tiles(45, 2);
	private static readonly TileRef[] Row45Middle = Tiles(45, 1, 3, 4, 5, 6, 9);
	private static readonly TileRef[] Row45Right = Tiles(45, 10);
	private static readonly TileRef[] Row45BlackRight = Tiles(45, 7);
	private static readonly TileRef[] Row45LooseBlack = Tiles(45, 8);
	private static readonly TileRef[] Row45BlackLeft = Tiles(45, 0);

	private static readonly TileRef[] Row46Left = Tiles(46, 2);
	private static readonly TileRef[] Row46Middle = Tiles(46, 1, 3, 4, 5, 6);
	private static readonly TileRef[] Row46Right = Tiles(46, 9);
	private static readonly TileRef[] Row46BlackRight = Tiles(46, 7);
	private static readonly TileRef[] Row46LooseBlack = Tiles(46, 8);
	private static readonly TileRef[] Row46BlackLeft = Tiles(46, 0);

	private static readonly HorizontalStamp Row47Left = Stamp(47, 2, 3);
	private static readonly TileRef[] Row47Middle = Tiles(47, 4, 5, 9);
	private static readonly TileRef[] Row47Right = Tiles(47, 10);

	private static readonly TileRef[] Row48Left = Tiles(48, 3);
	private static readonly TileRef[] Row48Middle = Tiles(48, 4, 5, 6);
	private static readonly TileRef[] Row48BlackRight = Tiles(48, 7);
	private static readonly TileRef[] Row48LooseBlack = Tiles(48, 8);
	private static readonly TileRef[] Row48BlackLeft = Tiles(48, 1);
	private static readonly HorizontalStamp Row48Right = Stamp(48, 9, 10);

	private static readonly TileRef[] Row49Left = Tiles(49, 8);
	private static readonly TileRef[] Row49Middle = Tiles(49, 0, 1, 2, 3, 4);
	private static readonly TileRef[] Row49Right = Tiles(49, 5);

	private static readonly TileRef[] Row50Left = Tiles(50, 8);
	private static readonly TileRef[] Row50Middle = Tiles(50, 9, 10, 11, 12);
	private static readonly TileRef[] Row50Right = Tiles(50, 13);

	private static readonly TileRef[] Row51LeftA = Tiles(51, 0);
	private static readonly TileRef[] Row51MiddleA = Tiles(51, 1, 2, 3, 4);
	private static readonly TileRef[] Row51RightA = Tiles(51, 5);

	private static readonly TileRef[] Row51LeftB = Tiles(51, 8);
	private static readonly TileRef[] Row51MiddleB = Tiles(51, 9, 10, 11);
	private static readonly HorizontalStamp Row51RightB = Stamp(51, 12, 13);

	public override void _Ready()
	{
		_random.Randomize();
		AddToGroup("scenery_generator");
		_blocksTexture = ResourceLoader.Load<Texture2D>("res://assets/24bit/Blocks.png");

		if (_blocksTexture == null)
		{
			GD.PrintErr("Could not load Blocks.png");
			return;
		}

		SpawnInitialScenery();

		_leftSpawnTimer = _random.RandfRange(3f, 5f);
		_rightSpawnTimer = _random.RandfRange(3f, 5f);
		_middleSpawnTimer = _random.RandfRange(7f, 11f);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		MoveFormations(dt);
		UpdateSpawner(ref _leftSpawnTimer, dt, SpawnSide.Left, 3f, 5f);
		UpdateSpawner(ref _rightSpawnTimer, dt, SpawnSide.Right, 3f, 5f);
		UpdateSpawner(ref _middleSpawnTimer, dt, SpawnSide.Middle, 7f, 11f);
	}

	// Initial scenery
	private void SpawnInitialScenery()
	{
		for (int i = 0; i < 4; i++)
		{
			float y = -120f + i * 220f + _random.RandfRange(-35f, 35f);
			SpawnFormation(i % 2 == 0 ? SpawnSide.Left : SpawnSide.Right, y);
		}

		if (_random.Randf() < 0.45f)
			SpawnFormation(SpawnSide.Middle, _random.RandfRange(180f, 500f));
	}

	private void UpdateSpawner(ref float timer, float delta, SpawnSide side, float minDelay, float maxDelay)
	{
		timer -= delta;

		if (timer > 0f)
			return;

		if (Generating)
			SpawnFormation(side);

		timer = _random.RandfRange(minDelay, maxDelay);
	}

	// Formation
	private void SpawnFormation(SpawnSide side, float? startY = null)
	{
		Node2D formation = new() { Name = "RockFormation" };
		AddChild(formation);

		int sourceStart = _random.RandiRange(43, 49);
		int maximumHeight = 52 - sourceStart;
		bool smallMiddle = side == SpawnSide.Middle;

		int height = smallMiddle
			? _random.RandiRange(3, Mathf.Min(4, maximumHeight))
			: _random.RandiRange(3, Mathf.Min(6, maximumHeight));

		int[] widths = new int[height];

		widths[0] = smallMiddle
			? _random.RandiRange(3, 4)
			: _random.RandiRange(3, 8);

		int maxWidth = widths[0];

		for (int row = 1; row < height; row++)
		{
			int maxRowWidth = smallMiddle ? 5 : 9;

			widths[row] = Mathf.Clamp(
				widths[row - 1] + _random.RandiRange(-1, 1),
				3,
				maxRowWidth
			);

			int sourceRow = sourceStart + row;

			if (sourceRow == 43 || sourceRow == 48 || sourceRow == 51)
				widths[row] = Mathf.Max(widths[row], 4);

			maxWidth = Mathf.Max(maxWidth, widths[row]);
		}

		for (int row = 0; row < height; row++)
		{
			int sourceRow = sourceStart + row;
			int startColumn = (maxWidth - widths[row]) / 2;
			bool allowBlack = row != 0 && row != height - 1;

			BuildSourceRow(
				formation,
				row,
				sourceRow,
				startColumn,
				widths[row],
				allowBlack
			);
		}

		float formationWidth = maxWidth * WorldTileSize;
		float formationHeight = height * WorldTileSize;

		formation.Position = new Vector2(
			GetSpawnX(formationWidth, side),
			startY ?? -formationHeight - 50f
		);
	}

	// Source rows
	private void BuildSourceRow(Node2D formation, int row, int sourceRow, int start, int width, bool allowBlack)
	{
		switch (sourceRow)
		{
			case 43:
				BuildRow43(formation, row, start, width, allowBlack);
				break;

			case 44:
				BuildRow44(formation, row, start, width, allowBlack);
				break;

			case 45:
				BuildOptionalBlackRow(
					formation, row, start, width, allowBlack,
					Row45Left, Row45Middle, Row45Right,
					Row45BlackRight, Row45LooseBlack, Row45BlackLeft
				);
				break;

			case 46:
				BuildOptionalBlackRow(
					formation, row, start, width, allowBlack,
					Row46Left, Row46Middle, Row46Right,
					Row46BlackRight, Row46LooseBlack, Row46BlackLeft
				);
				break;

			case 47:
				BuildRow47(formation, row, start, width);
				break;

			case 48:
				BuildRow48(formation, row, start, width, allowBlack);
				break;

			case 49:
				BuildNormalRow(formation, row, start, width, Row49Left, Row49Middle, Row49Right);
				break;

			case 50:
				BuildNormalRow(formation, row, start, width, Row50Left, Row50Middle, Row50Right);
				break;

			case 51:
				BuildRow51(formation, row, start, width);
				break;
		}
	}

	private void BuildOptionalBlackRow(
		Node2D formation,
		int row,
		int start,
		int width,
		bool allowBlack,
		TileRef[] left,
		TileRef[] middle,
		TileRef[] right,
		TileRef[] blackRight,
		TileRef[] looseBlack,
		TileRef[] blackLeft)
	{
		if (allowBlack)
			BuildBlackRow(formation, row, start, width, left, middle, right, blackRight, looseBlack, blackLeft);
		else
			BuildNormalRow(formation, row, start, width, left, middle, right);
	}

	// Row 43
	private void BuildRow43(Node2D formation, int row, int start, int width, bool allowBlack)
	{
		width = Mathf.Max(width, 4);

		int end = start + width - 1;
		TileRef previous = Pick(Row43Left);

		CreateTile(formation, previous, start, row);

		int insideStart = start + 1;
		int insideEnd = end - 2;
		int insideLength = insideEnd - insideStart + 1;

		bool makeBlack = allowBlack && insideLength >= 5 && _random.Randf() < 0.25f;
		int blackStart = makeBlack ? _random.RandiRange(insideStart + 1, insideEnd - 3) : -1;

		for (int column = insideStart; column <= insideEnd;)
		{
			if (makeBlack && column == blackStart)
			{
				previous = CreateBlackRun(
					formation, row, column,
					Row43BlackRight, Row43LooseBlack, Row43BlackLeft
				);

				column += 3;
				continue;
			}

			previous = PickDifferent(Row43Middle, previous);
			CreateTile(formation, previous, column++, row);
		}

		CreateStamp(formation, Row43Right, end - 1, row);
	}

	// Normal rows
	private void BuildNormalRow(Node2D formation, int row, int start, int width, TileRef[] left, TileRef[] middle, TileRef[] right)
	{
		int end = start + width - 1;
		TileRef previous = Pick(left);

		CreateTile(formation, previous, start, row);

		for (int column = start + 1; column < end; column++)
		{
			previous = PickDifferent(middle, previous);
			CreateTile(formation, previous, column, row);
		}

		CreateTile(formation, Pick(right), end, row);
	}

	// Black rows
	private void BuildBlackRow(
		Node2D formation,
		int row,
		int start,
		int width,
		TileRef[] left,
		TileRef[] middle,
		TileRef[] right,
		TileRef[] blackRight,
		TileRef[] looseBlack,
		TileRef[] blackLeft)
	{
		int end = start + width - 1;
		TileRef previous = Pick(left);

		CreateTile(formation, previous, start, row);

		int insideStart = start + 1;
		int insideEnd = end - 1;
		int insideLength = insideEnd - insideStart + 1;

		bool makeBlack = insideLength >= 5 && _random.Randf() < 0.25f;
		int blackStart = makeBlack ? _random.RandiRange(insideStart + 1, insideEnd - 3) : -1;

		for (int column = insideStart; column <= insideEnd;)
		{
			if (makeBlack && column == blackStart)
			{
				previous = CreateBlackRun(
					formation, row, column,
					blackRight, looseBlack, blackLeft
				);

				column += 3;
				continue;
			}

			previous = PickDifferent(middle, previous);
			CreateTile(formation, previous, column++, row);
		}

		CreateTile(formation, Pick(right), end, row);
	}

	// Row 44
	private void BuildRow44(Node2D formation, int row, int start, int width, bool allowBlack)
	{
		int end = start + width - 1;
		TileRef previous = Pick(Row44Left);

		CreateTile(formation, previous, start, row);

		for (int column = start + 1; column < end;)
		{
			bool useBlack =
				allowBlack &&
				column > start + 1 &&
				column + 2 < end &&
				_random.Randf() < 0.12f;

			if (useBlack)
			{
				CreateStamp(formation, Row44Black, column, row);
				previous = Row44Black.Second;
				column += 2;
				continue;
			}

			previous = PickDifferent(Row44Middle, previous);
			CreateTile(formation, previous, column++, row);
		}

		CreateTile(formation, Pick(Row44Right), end, row);
	}

	// Row 47
	private void BuildRow47(Node2D formation, int row, int start, int width)
	{
		width = Mathf.Max(width, 3);
		int end = start + width - 1;

		CreateStamp(formation, Row47Left, start, row);

		TileRef previous = Row47Left.Second;

		for (int column = start + 2; column < end; column++)
		{
			previous = PickDifferent(Row47Middle, previous);
			CreateTile(formation, previous, column, row);
		}

		CreateTile(formation, Pick(Row47Right), end, row);
	}

	// Row 48
	private void BuildRow48(Node2D formation, int row, int start, int width, bool allowBlack)
	{
		width = Mathf.Max(width, 4);

		int end = start + width - 1;
		int insideEnd = end - 2;
		TileRef previous = Pick(Row48Left);

		CreateTile(formation, previous, start, row);

		for (int column = start + 1; column <= insideEnd;)
		{
			int remaining = insideEnd - column + 1;

			if (allowBlack && remaining >= 5 && _random.Randf() < 0.15f)
			{
				previous = CreateBlackRun(
					formation, row, column,
					Row48BlackRight, Row48LooseBlack, Row48BlackLeft
				);

				column += 3;
				continue;
			}

			previous = PickDifferent(Row48Middle, previous);
			CreateTile(formation, previous, column++, row);
		}

		CreateStamp(formation, Row48Right, end - 1, row);
	}

	// Row 51
	private void BuildRow51(Node2D formation, int row, int start, int width)
	{
		if (_random.Randf() >= 0.5f)
		{
			BuildNormalRow(formation, row, start, width, Row51LeftA, Row51MiddleA, Row51RightA);
			return;
		}

		width = Mathf.Max(width, 4);

		int end = start + width - 1;
		TileRef previous = Pick(Row51LeftB);

		CreateTile(formation, previous, start, row);

		for (int column = start + 1; column <= end - 2; column++)
		{
			previous = PickDifferent(Row51MiddleB, previous);
			CreateTile(formation, previous, column, row);
		}

		CreateStamp(formation, Row51RightB, end - 1, row);
	}

	// Position
	private float GetSpawnX(float width, SpawnSide side)
	{
		float halfTile = WorldTileSize * 0.5f;
		float clip = _random.RandfRange(WorldTileSize * 0.5f, WorldTileSize * 1.5f);

		if (side == SpawnSide.Left)
			return halfTile - clip;

		if (side == SpawnSide.Right)
			return ScreenWidth - width + halfTile + clip;

		float minX = ScreenWidth * 0.30f;
		float maxX = ScreenWidth * 0.70f - width;

		return maxX < minX
			? (ScreenWidth - width) / 2f
			: _random.RandfRange(minX, maxX);
	}

	// Movement
	private void MoveFormations(float delta)
	{
		foreach (Node child in GetChildren())
		{
			if (child is not Node2D formation)
				continue;

			formation.Position += Vector2.Down * ScrollSpeed * delta;

			if (formation.Position.Y > ScreenHeight + 500f)
				formation.QueueFree();
		}
	}

	// Tile creation
	private void CreateTile(Node2D formation, TileRef tile, int column, int row)
	{
		AtlasTexture texture = new()
		{
			Atlas = _blocksTexture,
			Region = new Rect2(
				tile.Column * TileSize + TileCrop,
				(tile.Row - 1) * TileSize + TileCrop,
				CroppedTileSize,
				CroppedTileSize
			)
		};

		Sprite2D sprite = new()
		{
			Texture = texture,
			Position = new Vector2(column * WorldTileSize, row * WorldTileSize),
			Scale = Vector2.One * CroppedTileScale
		};

		formation.AddChild(sprite);
	}

	private TileRef CreateBlackRun(Node2D formation, int row, int column, TileRef[] right, TileRef[] loose, TileRef[] left)
	{
		TileRef rightTile = Pick(right);
		TileRef looseTile = Pick(loose);
		TileRef leftTile = Pick(left);

		CreateTile(formation, rightTile, column, row);
		CreateTile(formation, looseTile, column + 1, row);
		CreateTile(formation, leftTile, column + 2, row);

		return leftTile;
	}

	private void CreateStamp(Node2D formation, HorizontalStamp stamp, int column, int row)
	{
		CreateTile(formation, stamp.First, column, row);
		CreateTile(formation, stamp.Second, column + 1, row);
	}

	// Tile helpers
	private TileRef Pick(TileRef[] tiles)
	{
		return tiles[_random.RandiRange(0, tiles.Length - 1)];
	}

	private TileRef PickDifferent(TileRef[] tiles, TileRef previous)
	{
		if (tiles.Length == 1)
			return tiles[0];

		TileRef chosen;

		do
			chosen = Pick(tiles);
		while (chosen.Column == previous.Column && chosen.Row == previous.Row);

		return chosen;
	}

	private static TileRef[] Tiles(int row, params int[] columns)
	{
		TileRef[] tiles = new TileRef[columns.Length];

		for (int i = 0; i < columns.Length; i++)
			tiles[i] = new TileRef(columns[i], row);

		return tiles;
	}

	private static HorizontalStamp Stamp(int row, int first, int second)
	{
		return new HorizontalStamp(
			new TileRef(first, row),
			new TileRef(second, row)
		);
	}

	private readonly record struct TileRef(int Column, int Row);
	private readonly record struct HorizontalStamp(TileRef First, TileRef Second);

	private enum SpawnSide
	{
		Left,
		Middle,
		Right
	}
}
