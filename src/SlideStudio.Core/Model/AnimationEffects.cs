namespace SlideStudio.Core.Model;

/// <summary>Effets joués lorsqu'un élément apparaît dans le diaporama.</summary>
public enum EntranceAnimation
{
    /// <summary>Aucun effet.</summary>
    None,
    /// <summary>Apparition progressive.</summary>
    Fade,
    /// <summary>Arrivée depuis la gauche.</summary>
    FlyFromLeft,
    /// <summary>Arrivée depuis la droite.</summary>
    FlyFromRight,
    /// <summary>Arrivée depuis le bas.</summary>
    FlyFromBottom,
    /// <summary>Agrandissement depuis le centre.</summary>
    Zoom
}

/// <summary>Effets joués sur un élément après son apparition.</summary>
public enum EmphasisAnimation
{
    /// <summary>Aucun effet.</summary>
    None,
    /// <summary>Variation brève de taille.</summary>
    Pulse,
    /// <summary>Agrandissement puis retour à la taille initiale.</summary>
    Grow,
    /// <summary>Rotation complète.</summary>
    Spin
}

/// <summary>Effets joués lorsqu'un élément quitte la diapositive.</summary>
public enum ExitAnimation
{
    /// <summary>Aucun effet.</summary>
    None,
    /// <summary>Disparition progressive.</summary>
    Fade,
    /// <summary>Départ vers la gauche.</summary>
    FlyToLeft,
    /// <summary>Départ vers la droite.</summary>
    FlyToRight,
    /// <summary>Réduction jusqu'à disparition.</summary>
    Shrink
}

/// <summary>Effet de passage entre deux diapositives du diaporama.</summary>
public enum SlideTransition
{
    /// <summary>Changement immédiat.</summary>
    None,
    /// <summary>Fondu enchaîné.</summary>
    Fade,
    /// <summary>La nouvelle diapositive pousse l'ancienne vers la gauche.</summary>
    PushLeft,
    /// <summary>La nouvelle diapositive pousse l'ancienne vers la droite.</summary>
    PushRight,
    /// <summary>Balayage horizontal.</summary>
    Wipe
}
