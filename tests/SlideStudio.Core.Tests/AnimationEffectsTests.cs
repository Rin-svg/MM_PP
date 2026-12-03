using SlideStudio.Core;
using SlideStudio.Core.Model;
using Xunit;

namespace SlideStudio.Core.Tests;

public sealed class AnimationEffectsTests
{
    [Fact]
    public void Cloning_a_slide_preserves_its_transition_and_element_animations()
    {
        Slide slide = new()
        {
            Transition = SlideTransition.PushLeft
        };
        TextElement element = new(new ElementFrame(10, 20, 300, 80), "Bonjour")
        {
            EntranceAnimation = EntranceAnimation.FlyFromRight,
            EmphasisAnimation = EmphasisAnimation.Pulse,
            ExitAnimation = ExitAnimation.Fade
        };
        slide.AddElement(element);

        Slide clone = slide.Clone();
        TextElement clonedElement = Assert.IsType<TextElement>(Assert.Single(clone.Elements));

        Assert.Equal(SlideTransition.PushLeft, clone.Transition);
        Assert.Equal(EntranceAnimation.FlyFromRight, clonedElement.EntranceAnimation);
        Assert.Equal(EmphasisAnimation.Pulse, clonedElement.EmphasisAnimation);
        Assert.Equal(ExitAnimation.Fade, clonedElement.ExitAnimation);
        Assert.NotEqual(element.Id, clonedElement.Id);
    }

    [Fact]
    public void Invalid_animation_values_are_rejected()
    {
        TextElement element = new(new ElementFrame(10, 20, 300, 80), "Bonjour");
        Slide slide = new();

        Assert.Throws<DocumentValidationException>(() => element.EntranceAnimation = (EntranceAnimation)99);
        Assert.Throws<DocumentValidationException>(() => element.EmphasisAnimation = (EmphasisAnimation)99);
        Assert.Throws<DocumentValidationException>(() => element.ExitAnimation = (ExitAnimation)99);
        Assert.Throws<DocumentValidationException>(() => slide.Transition = (SlideTransition)99);
    }
}
