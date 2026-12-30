using Wellbeing.Core;

namespace Wellbeing;

internal sealed record Cue(ReminderKind Kind, string Title, string Caption, string Color, string Tint, string Icon)
{
    // 24 x 24 line drawings for the settings list.
    public static readonly Cue[] All =
    [
        new(ReminderKind.Blink, "Blink", "Close your eyes gently", "#117668", "#E0F4EC",
            "M2 12 Q6 4.8 12 4.8 Q18 4.8 22 12 Q18 19.2 12 19.2 Q6 19.2 2 12Z M15.4 12 A3.4 3.4 0 1 1 8.6 12 A3.4 3.4 0 1 1 15.4 12"),
        new(ReminderKind.Distance, "Look away", "Focus on something far away", "#3B679E", "#E8F1FF",
            "M2 19 L9 7 16 19 Z M14 15 L17.5 10 23 19 H16 M16.5 5.5 A2.5 2.5 0 1 1 11.5 5.5 A2.5 2.5 0 1 1 16.5 5.5"),
        new(ReminderKind.Posture, "Sit tall", "Sit back and lengthen your spine", "#895187", "#F6EBF7",
            "M14 4 A2.5 2.5 0 1 1 9 4 A2.5 2.5 0 1 1 14 4 M10 9 L10 13 Q10 15 12 15 H16 Q18 15 18 17 V21 M11 9 L14 12 H19 M5 9 V15 Q5 19 9 19 H13 M8 19 V22"),
        new(ReminderKind.Feet, "Feet down", "Rest both feet on the floor or a footrest", "#A36026", "#FFF0DF",
            "M5 3 V12 Q4 13 4 15 V16 Q4 18 6 18 H19 Q21 18 21 16 Q21 14 17 14 L10 10 V3 M2 21 H22"),
        new(ReminderKind.Shoulders, "Relax shoulders", "Let your shoulders drop", "#117668", "#E0F4EC",
            "M15.5 6.8 A3.5 4.2 0 1 1 8.5 6.8 A3.5 4.2 0 1 1 15.5 6.8 M9 12 Q9 15 5 15 Q2 15 2 20 M15 12 Q15 15 19 15 Q22 15 22 20 M3.5 5 V11 M1 8.5 L3.5 11 6 8.5 M20.5 5 V11 M18 8.5 L20.5 11 23 8.5"),
        new(ReminderKind.Hands, "Relax hands", "Uncurl your fingers", "#8655A0", "#F2EBFD",
            "M6.5 13 V6 A1.7 1.7 0 0 1 9.9 6 V11 V3.6 A1.7 1.7 0 0 1 13.3 3.6 V11 V5 A1.7 1.7 0 0 1 16.7 5 V11 V7.6 A1.7 1.7 0 0 1 20.1 7.6 V14 Q20.1 22 13 22 Q9 22 6 18 L2 12 Q1 9 4 10 Z"),
        new(ReminderKind.Stand, "Stand up", "Stand or change position", "#4568A4", "#E8F1FF",
            "M14.5 4 A2.5 2.5 0 1 1 9.5 4 A2.5 2.5 0 1 1 14.5 4 M3 6 Q12 13 21 6 M12 9.6 V14 M8 22 L12 14 16 22"),
        new(ReminderKind.Water, "Drink water", "Take a sip of water", "#177491", "#E3F5FA",
            "M12 2 C10 6 5 10 5 14 A7 7 0 0 0 19 14 C19 10 14 6 12 2 Z M9 14 Q9 17 12 18")
    ];

    public static Cue Get(ReminderKind kind) => All.First(c => c.Kind == kind);
}
