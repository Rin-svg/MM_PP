
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using SlideStudio.Core;
using SlideStudio.Core.Model;
using SlideStudio.UI.Canvas;

namespace SlideStudio.UI;

/// <summary>
/// Affiche une présentation en plein écran avec navigation au clavier.
/// </summary>
public class SlideshowForm : Form
{
    private readonly List<Image> _slides;

    private readonly Slide[]? _presentationSlides;

    private readonly SlideRenderer? _renderer;

    private readonly PictureBox _pictureBox;

    private readonly Label _slideCounterLabel;

    private int _currentIndex;

    private bool _blackScreen;

    private Bitmap? _renderedSlide;

    private readonly System.Windows.Forms.Timer _playbackTimer = new() { Interval = 16 };

    private PlaybackMode _playbackMode;

    private long _phaseStartedAt;

    private int _pendingSlideIndex = -1;

    private Bitmap? _transitionTarget;

    private SlideTransition _activeTransition;

    /// <summary>
    /// Crée un diaporama à partir d'une collection d'images.
    /// </summary>
    public SlideshowForm(IEnumerable<Image> slides)
    {
        ArgumentNullException.ThrowIfNull(slides);

        _slides = [];

        try
        {
            foreach (Image slide in slides)
            {
                ArgumentNullException.ThrowIfNull(slide);
                _slides.Add(new Bitmap(slide));
            }

            if (_slides.Count == 0)
            {
                throw new ArgumentException(
                    "Le diaporama doit contenir au moins une image.",
                    nameof(slides));
            }
        }
        catch
        {
            foreach (Image slide in _slides)
            {
                slide.Dispose();
            }

            throw;
        }

        _pictureBox = CreatePictureBox();
        _slideCounterLabel = CreateSlideCounter();

        InitializeWindow();

        Controls.Add(_pictureBox);
        Controls.Add(_slideCounterLabel);

        _slideCounterLabel.BringToFront();

        ConfigurePlayback();
        ShowSlide();
    }

    /// <summary>
    /// Crée un diaporama depuis une présentation et ses médias.
    /// </summary>
    public SlideshowForm(
        IReadOnlyList<Slide> slides,
        MediaStore mediaStore)
    {
        ArgumentNullException.ThrowIfNull(slides);
        ArgumentNullException.ThrowIfNull(mediaStore);

        if (slides.Count == 0)
        {
            throw new ArgumentException(
                "Le diaporama doit contenir au moins une diapositive.",
                nameof(slides));
        }

        _slides = [];
        _presentationSlides = slides.ToArray();

        _renderer = new SlideRenderer();
        _renderer.SetMediaStore(mediaStore);

        _pictureBox = CreatePictureBox();
        _slideCounterLabel = CreateSlideCounter();

        InitializeWindow();

        Controls.Add(_pictureBox);
        Controls.Add(_slideCounterLabel);

        _slideCounterLabel.BringToFront();

        try
        {
            ConfigurePlayback();
            ShowSlide();
        }
        catch
        {
            _renderer.Dispose();
            _pictureBox.Dispose();
            _slideCounterLabel.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Crée la zone d'affichage des diapositives.
    /// </summary>
    private static PictureBox CreatePictureBox()
    {
        return new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Black
        };
    }

    /// <summary>
    /// Crée le compteur de diapositives.
    /// </summary>
    private static Label CreateSlideCounter()
    {
        return new Label
        {
            AutoSize = true,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(45, 45, 45),
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            Padding = new Padding(12, 8, 12, 8),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right
        };
    }

    /// <summary>
    /// Initialise les paramètres de la fenêtre.
    /// </summary>
    private void InitializeWindow()
    {
        Text = "SlideStudio - Diaporama";
        WindowState = FormWindowState.Maximized;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.Black;
        KeyPreview = true;

        KeyDown += SlideshowForm_KeyDown;
        Resize += SlideshowForm_Resize;
    }

    private void ConfigurePlayback()
    {
        _playbackTimer.Tick += PlaybackTimer_Tick;
        _pictureBox.Paint += PictureBox_Paint;
    }

    /// <summary>
    /// Libère les ressources utilisées par le diaporama.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pictureBox.Image = null;

            _renderedSlide?.Dispose();
            _transitionTarget?.Dispose();
            _playbackTimer.Dispose();
            _renderer?.Dispose();

            foreach (Image slide in _slides)
            {
                slide.Dispose();
            }

            _slideCounterLabel.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Affiche la diapositive actuellement sélectionnée.
    /// </summary>
    private void ShowSlide()
    {
        if (_presentationSlides is not null && _renderer is not null)
        {
            SetRenderedSlide(_renderer.Render(
                _presentationSlides[_currentIndex],
                new Size((int)Presentation.SlideWidth, (int)Presentation.SlideHeight)));
            StartElementAnimation(ElementAnimationPhase.Entrance);
        }
        else if (_slides.Count > 0)
        {
            _pictureBox.Image = _slides[_currentIndex];
        }

        _blackScreen = false;
        _pictureBox.Visible = true;
        _slideCounterLabel.Visible = true;

        int totalSlides =
            _presentationSlides?.Length ?? _slides.Count;

        _slideCounterLabel.Text =
            $"Diapositive {_currentIndex + 1} / {totalSlides}";

        PositionSlideCounter();
        _slideCounterLabel.BringToFront();
    }

    private void RequestSlide(int index)
    {
        if (_playbackMode != PlaybackMode.None
            || _presentationSlides is null
            || index < 0
            || index >= _presentationSlides.Length)
        {
            return;
        }

        Slide currentSlide = _presentationSlides[_currentIndex];
        if (currentSlide.Elements.Any(element => element.ExitAnimation != ExitAnimation.None))
        {
            _pendingSlideIndex = index;
            StartElementAnimation(ElementAnimationPhase.Exit);
            return;
        }

        MoveToSlide(index);
    }

    private void MoveToSlide(int index)
    {
        if (_presentationSlides is null || _renderer is null)
        {
            _currentIndex = index;
            ShowSlide();
            return;
        }

        Bitmap target = _renderer.Render(
            _presentationSlides[index],
            new Size((int)Presentation.SlideWidth, (int)Presentation.SlideHeight));
        _currentIndex = index;
        UpdateSlideCounter();

        SlideTransition transition = _presentationSlides[index].Transition;
        if (_renderedSlide is not null && transition != SlideTransition.None)
        {
            _transitionTarget?.Dispose();
            _transitionTarget = target;
            _activeTransition = transition;
            _phaseStartedAt = Environment.TickCount64;
            _playbackMode = PlaybackMode.Transition;
            _pictureBox.Image = null;
            _playbackTimer.Start();
            _pictureBox.Invalidate();
            return;
        }

        SetRenderedSlide(target);
        StartElementAnimation(ElementAnimationPhase.Entrance);
    }

    private void StartElementAnimation(ElementAnimationPhase phase)
    {
        if (_presentationSlides is null || _renderer is null)
        {
            _playbackMode = PlaybackMode.None;
            return;
        }

        Slide slide = _presentationSlides[_currentIndex];
        bool hasAnimation = phase switch
        {
            ElementAnimationPhase.Entrance => slide.Elements.Any(element => element.EntranceAnimation != EntranceAnimation.None),
            ElementAnimationPhase.Emphasis => slide.Elements.Any(element => element.EmphasisAnimation != EmphasisAnimation.None),
            ElementAnimationPhase.Exit => slide.Elements.Any(element => element.ExitAnimation != ExitAnimation.None),
            _ => false
        };
        if (!hasAnimation)
        {
            if (phase == ElementAnimationPhase.Entrance)
            {
                StartElementAnimation(ElementAnimationPhase.Emphasis);
            }
            else if (phase == ElementAnimationPhase.Exit)
            {
                CompleteExitAnimation();
            }
            else
            {
                _playbackMode = PlaybackMode.None;
            }
            return;
        }

        _playbackMode = phase switch
        {
            ElementAnimationPhase.Entrance => PlaybackMode.Entrance,
            ElementAnimationPhase.Emphasis => PlaybackMode.Emphasis,
            _ => PlaybackMode.Exit
        };
        _phaseStartedAt = Environment.TickCount64;
        _playbackTimer.Start();
    }

    private void PlaybackTimer_Tick(object? sender, EventArgs e)
    {
        double duration = _playbackMode == PlaybackMode.Emphasis ? 800 : 450;
        double progress = Math.Clamp((Environment.TickCount64 - _phaseStartedAt) / duration, 0, 1);
        if (_playbackMode == PlaybackMode.Transition)
        {
            _pictureBox.Invalidate();
            if (progress >= 1)
            {
                _playbackTimer.Stop();
                Bitmap target = _transitionTarget
                    ?? throw new InvalidOperationException("La cible de transition est absente.");
                _transitionTarget = null;
                SetRenderedSlide(target);
                StartElementAnimation(ElementAnimationPhase.Entrance);
            }
            return;
        }

        if (_presentationSlides is null || _renderer is null)
        {
            _playbackTimer.Stop();
            _playbackMode = PlaybackMode.None;
            return;
        }

        ElementAnimationPhase phase = _playbackMode switch
        {
            PlaybackMode.Entrance => ElementAnimationPhase.Entrance,
            PlaybackMode.Emphasis => ElementAnimationPhase.Emphasis,
            PlaybackMode.Exit => ElementAnimationPhase.Exit,
            _ => throw new InvalidOperationException("Phase d'animation invalide.")
        };
        SetRenderedSlide(_renderer.RenderAnimated(
            _presentationSlides[_currentIndex],
            new Size((int)Presentation.SlideWidth, (int)Presentation.SlideHeight),
            phase,
            progress));

        if (progress < 1)
        {
            return;
        }

        _playbackTimer.Stop();
        if (phase == ElementAnimationPhase.Entrance)
        {
            StartElementAnimation(ElementAnimationPhase.Emphasis);
        }
        else if (phase == ElementAnimationPhase.Exit)
        {
            CompleteExitAnimation();
        }
        else
        {
            SetRenderedSlide(_renderer.Render(
                _presentationSlides[_currentIndex],
                new Size((int)Presentation.SlideWidth, (int)Presentation.SlideHeight)));
            _playbackMode = PlaybackMode.None;
        }
    }

    private void CompleteExitAnimation()
    {
        _playbackTimer.Stop();
        int nextIndex = _pendingSlideIndex;
        _pendingSlideIndex = -1;
        _playbackMode = PlaybackMode.None;
        if (nextIndex >= 0)
        {
            MoveToSlide(nextIndex);
        }
    }

    private void SetRenderedSlide(Bitmap slide)
    {
        Bitmap? previousSlide = _renderedSlide;
        _renderedSlide = slide;
        _pictureBox.Image = slide;
        previousSlide?.Dispose();
    }

    private void PictureBox_Paint(object? sender, PaintEventArgs e)
    {
        if (_playbackMode != PlaybackMode.Transition
            || _renderedSlide is null
            || _transitionTarget is null)
        {
            return;
        }

        double progress = Math.Clamp((Environment.TickCount64 - _phaseStartedAt) / 450d, 0, 1);
        Rectangle bounds = GetImageBounds(_pictureBox.ClientRectangle, _transitionTarget.Size);
        Graphics graphics = e.Graphics;
        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        if (_activeTransition == SlideTransition.Fade)
        {
            graphics.DrawImage(_renderedSlide, bounds);
            using ImageAttributes attributes = new();
            attributes.SetColorMatrix(new ColorMatrix { Matrix33 = (float)progress });
            graphics.DrawImage(
                _transitionTarget,
                bounds,
                0,
                0,
                _transitionTarget.Width,
                _transitionTarget.Height,
                GraphicsUnit.Pixel,
                attributes);
        }
        else if (_activeTransition is SlideTransition.PushLeft or SlideTransition.PushRight)
        {
            int direction = _activeTransition == SlideTransition.PushLeft ? 1 : -1;
            int offset = (int)(bounds.Width * progress * direction);
            graphics.DrawImage(_renderedSlide, new Rectangle(bounds.X - offset, bounds.Y, bounds.Width, bounds.Height));
            graphics.DrawImage(_transitionTarget, new Rectangle(bounds.X + direction * (bounds.Width - offset * direction), bounds.Y, bounds.Width, bounds.Height));
        }
        else
        {
            graphics.DrawImage(_renderedSlide, bounds);
            GraphicsState state = graphics.Save();
            graphics.SetClip(new Rectangle(bounds.X, bounds.Y, (int)(bounds.Width * progress), bounds.Height));
            graphics.DrawImage(_transitionTarget, bounds);
            graphics.Restore(state);
        }
    }

    private static Rectangle GetImageBounds(Rectangle available, Size imageSize)
    {
        float scale = Math.Min(available.Width / (float)imageSize.Width, available.Height / (float)imageSize.Height);
        int width = (int)(imageSize.Width * scale);
        int height = (int)(imageSize.Height * scale);
        return new Rectangle(
            available.X + (available.Width - width) / 2,
            available.Y + (available.Height - height) / 2,
            width,
            height);
    }

    private void UpdateSlideCounter()
    {
        int totalSlides = _presentationSlides?.Length ?? _slides.Count;
        _slideCounterLabel.Text = $"Diapositive {_currentIndex + 1} / {totalSlides}";
        PositionSlideCounter();
    }

    /// <summary>
    /// Positionne le compteur en bas à droite.
    /// </summary>
    private void PositionSlideCounter()
    {
        int x = Math.Max(
            0,
            ClientSize.Width - _slideCounterLabel.Width - 25);

        int y = Math.Max(
            0,
            ClientSize.Height - _slideCounterLabel.Height - 25);

        _slideCounterLabel.Location = new Point(x, y);
    }

    /// <summary>
    /// Actualise la position du compteur au redimensionnement.
    /// </summary>
    private void SlideshowForm_Resize(object? sender, EventArgs e)
    {
        PositionSlideCounter();
    }

    /// <summary>
    /// Affiche les raccourcis clavier disponibles.
    /// </summary>
    private void ShowKeyboardHelp()
    {
        string helpMessage =
            "RACCOURCIS DU DIAPORAMA\n\n" +
            "Flèche droite : diapositive suivante\n" +
            "Espace : diapositive suivante\n" +
            "Flèche gauche : diapositive précédente\n" +
            "B : activer ou désactiver l'écran noir\n" +
            "Échap : quitter la présentation\n" +
            "F1 : afficher cette aide";

        MessageBox.Show(
            this,
            helpMessage,
            "Aide - SlideStudio",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    /// <summary>
    /// Gère les commandes clavier du diaporama.
    /// </summary>
    private void SlideshowForm_KeyDown(
        object? sender,
        KeyEventArgs e)
    {
        SlideshowCommand command =
            SlideshowKeyboard.GetCommand(e.KeyCode);

        switch (command)
        {
            case SlideshowCommand.Exit:
                Close();
                break;

            case SlideshowCommand.ToggleBlackScreen:
                _blackScreen = !_blackScreen;
                _pictureBox.Visible = !_blackScreen;
                _slideCounterLabel.Visible = !_blackScreen;
                break;

            case SlideshowCommand.Next:
                if (!_blackScreen)
                {
                    int totalSlides =
                        _presentationSlides?.Length ?? _slides.Count;

                    if (_currentIndex < totalSlides - 1)
                    {
                        if (_presentationSlides is not null)
                        {
                            RequestSlide(_currentIndex + 1);
                        }
                        else
                        {
                            _currentIndex++;
                            ShowSlide();
                        }
                    }
                }
                break;

            case SlideshowCommand.Previous:
                if (!_blackScreen && _currentIndex > 0)
                {
                    if (_presentationSlides is not null)
                    {
                        RequestSlide(_currentIndex - 1);
                    }
                    else
                    {
                        _currentIndex--;
                        ShowSlide();
                    }
                }
                break;

            case SlideshowCommand.ShowHelp:
                ShowKeyboardHelp();
                break;

            case SlideshowCommand.None:
            default:
                break;
        }

        if (command != SlideshowCommand.None)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    private enum PlaybackMode
    {
        None,
        Entrance,
        Emphasis,
        Exit,
        Transition
    }
}
