using Godot;
using System.Collections.Generic;

public partial class PowerUpIndexMenu : Control
{
	private const string MainMenuScenePath = "res://UI/start_menu/start_menu.tscn";
	private const float ScrollSpeed = 520f;
	private const float PageFraction = 0.9f;

	private ScrollContainer _scroll;
	private VBoxContainer _listContainer;
	private Label _progressLabel;
	private Button _backButton;
	private AudioManager _audio;

	private float _scrollRemainder;

	// Icons animate together off one shared clock rather than each
	// running its own timer.
	private const float IconFps = 10f;
	private const int IconSize = 56;

	private sealed record IconSlot(TextureRect Rect, AtlasTexture Atlas, Vector2 FrameSize,
		int Columns, int Frames);

	private readonly List<IconSlot> _icons = new();
	private float _iconTimer;
	private int _iconFrame;

	public override void _Ready()
	{
		_scroll = GetNode<ScrollContainer>("CenterContainer/VBoxContainer/ScrollContainer");
		_listContainer = GetNode<VBoxContainer>(
			"CenterContainer/VBoxContainer/ScrollContainer/ListContainer");
		_progressLabel = GetNode<Label>("CenterContainer/VBoxContainer/ProgressLabel");
		_backButton = GetNode<Button>("CenterContainer/VBoxContainer/BackButton");

		_audio = GetNodeOrNull<AudioManager>("/root/AudioManager");

		_backButton.Pressed += OnBackPressed;
		_backButton.FocusEntered += OnButtonFocusEntered;
		_backButton.GrabFocus();

		Populate();
	}

	private void Populate()
	{
		var codex = GetNodeOrNull<PowerUpCodex>("/root/PowerUpCodex");

		if (codex == null)
		{
			GD.PushWarning("PowerUpIndexMenu: no PowerUpCodex autoload found.");
			_progressLabel.Text = "UNAVAILABLE";
			return;
		}

		_progressLabel.Text = $"{codex.DiscoveredCount} / {codex.TotalCount} DISCOVERED";

		foreach (PowerUpCodex.Entry entry in PowerUpCodex.AllEntries)
		{
			bool found = codex.IsDiscovered(entry.Type);

			// Icon on the left, name and description stacked beside it.
			var row = new HBoxContainer();
			row.AddThemeConstantOverride("separation", 12);
			row.AddChild(BuildIcon(entry, found));

			var textColumn = new VBoxContainer();
			textColumn.AddThemeConstantOverride("separation", 0);
			textColumn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

			var nameLabel = new Label
			{
				Text = found ? entry.Name.ToUpperInvariant() : "???",
				Modulate = found
					? new Color(1f, 0.9f, 0.4f)
					: new Color(0.45f, 0.5f, 0.6f)
			};
			nameLabel.AddThemeFontSizeOverride("font_size", 16);

			// Descriptions stay hidden until collected, so the index is
			// something the player fills in by playing rather than a
			// manual handed over up front.
			var descriptionLabel = new Label
			{
				Text = found
					? $"    {entry.Description}"
					: "    Not yet collected.",
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
				CustomMinimumSize = new Vector2(460, 0),
				Modulate = found
					? new Color(0.75f, 0.85f, 1f)
					: new Color(0.4f, 0.45f, 0.55f)
			};
			descriptionLabel.AddThemeFontSizeOverride("font_size", 8);

			textColumn.AddChild(nameLabel);
			textColumn.AddChild(descriptionLabel);
			row.AddChild(textColumn);
			_listContainer.AddChild(row);
		}
	}

	private Control BuildIcon(PowerUpCodex.Entry entry, bool found)
	{
		var holder = new Control
		{
			CustomMinimumSize = new Vector2(IconSize, IconSize)
		};

		Texture2D sheet = ResourceLoader.Exists(entry.TexturePath)
			? ResourceLoader.Load<Texture2D>(entry.TexturePath)
			: null;

		if (sheet == null)
			return holder;

		var frameSize = new Vector2(
			sheet.GetWidth() / (float)entry.Columns,
			sheet.GetHeight() / (float)entry.Rows);

		var atlas = new AtlasTexture
		{
			Atlas = sheet,
			Region = new Rect2(Vector2.Zero, frameSize)
		};

		var rect = new TextureRect
		{
			Texture = atlas,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			CustomMinimumSize = new Vector2(IconSize, IconSize),
			MouseFilter = Control.MouseFilterEnum.Ignore,

			// Undiscovered entries show as a dark silhouette: the shape
			// hints at what it is without giving it away.
			Modulate = found ? Colors.White : new Color(0.12f, 0.13f, 0.18f)
		};

		rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		holder.AddChild(rect);

		if (entry.AnimationFrames > 1)
			_icons.Add(new IconSlot(rect, atlas, frameSize, entry.Columns, entry.AnimationFrames));

		return holder;
	}

	private void AnimateIcons(float delta)
	{
		if (_icons.Count == 0)
			return;

		_iconTimer += delta;

		if (_iconTimer < 1f / IconFps)
			return;

		_iconTimer = 0f;
		_iconFrame++;

		foreach (IconSlot slot in _icons)
		{
			int frame = _iconFrame % slot.Frames;
			int column = frame % slot.Columns;
			int rowIndex = frame / slot.Columns;

			slot.Atlas.Region = new Rect2(
				new Vector2(column * slot.FrameSize.X, rowIndex * slot.FrameSize.Y),
				slot.FrameSize);
		}
	}

	public override void _Process(double delta)
	{
		AnimateIcons((float)delta);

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
			case Key.Pageup: ScrollBy(-page); break;
			case Key.Pagedown: ScrollBy(page); break;
			case Key.Home: ScrollBy(-MaxScroll()); break;
			case Key.End: ScrollBy(MaxScroll()); break;
			default: return;
		}

		GetViewport().SetInputAsHandled();
	}

	private void ScrollBy(int amount) =>
		_scroll.ScrollVertical = Mathf.Clamp(_scroll.ScrollVertical + amount, 0, MaxScroll());

	private int MaxScroll() =>
		Mathf.Max(0, Mathf.RoundToInt(_listContainer.Size.Y - _scroll.Size.Y));

	private void OnButtonFocusEntered() => _audio?.PlayMenuHover();

	private void OnBackPressed()
	{
		_audio?.PlayMenuSelect();
		GetTree().ChangeSceneToFile(MainMenuScenePath);
	}
}