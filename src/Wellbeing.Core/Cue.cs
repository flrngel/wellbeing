namespace Wellbeing.Core;

public sealed record Cue(ReminderKind Kind, string Group, string Title, string Caption, int Minutes, bool InStarterSet)
{
    public static IReadOnlyList<Cue> All { get; } = Array.AsReadOnly<Cue>(
    [
        new(ReminderKind.HeadBack, "Head & neck", "Bring your head back", "Ease your head back over your shoulders", 25, true),
        new(ReminderKind.LevelChin, "Head & neck", "Level your chin", "Lower your raised chin to a comfortable level", 40, false),
        new(ReminderKind.HeadTilt, "Head & neck", "Straighten a head tilt", "Bring your head gently back to center", 35, true),
        new(ReminderKind.ChinRest, "Head & neck", "Stop propping your chin", "Let your hand rest and lift your chin", 30, true),
        new(ReminderKind.PhoneShoulder, "Head & neck", "Free your shoulder", "Take the phone out from under your ear", 30, false),
        new(ReminderKind.PhoneLift, "Head & neck", "Raise your phone", "Lift the phone so you can look ahead", 30, false),

        new(ReminderKind.Posture, "Back & shoulders", "Sit tall", "Sit back and lengthen your spine", 30, true),
        new(ReminderKind.Shoulders, "Back & shoulders", "Relax shoulders", "Let your shoulders drop", 45, true),
        new(ReminderKind.SideLean, "Back & shoulders", "Even out your weight", "Ease out of a one-sided lean", 35, true),
        new(ReminderKind.TorsoTwist, "Back & shoulders", "Untwist your torso", "Turn your chair to face your work", 45, false),
        new(ReminderKind.SlideBack, "Back & shoulders", "Move back in your seat", "Slide your hips toward the backrest", 35, true),
        new(ReminderKind.Lumbar, "Back & shoulders", "Support your lower back", "Adjust support at the curve of your back", 90, false),

        new(ReminderKind.ElbowsIn, "Arms & hands", "Bring elbows in", "Relax your elbows toward your sides", 35, true),
        new(ReminderKind.Forearms, "Arms & hands", "Support your forearms", "Rest your forearms with shoulders relaxed", 45, false),
        new(ReminderKind.WristLevel, "Arms & hands", "Level your wrists", "Line up your hands with your forearms", 25, true),
        new(ReminderKind.WristSide, "Arms & hands", "Ease sideways wrist bend", "Straighten your hands as you type", 30, false),
        new(ReminderKind.DeskEdge, "Arms & hands", "Ease edge pressure", "Take pressure off the hard desk edge", 40, false),
        new(ReminderKind.MouseGrip, "Arms & hands", "Loosen your mouse grip", "Let your fingers rest lightly on the mouse", 30, true),
        new(ReminderKind.Hands, "Arms & hands", "Relax hands", "Uncurl your fingers", 25, true),

        new(ReminderKind.Feet, "Legs & feet", "Feet down", "Rest both feet on the floor or a footrest", 35, true),
        new(ReminderKind.UncrossLegs, "Legs & feet", "Uncross your legs", "Bring your knees side by side", 30, true),
        new(ReminderKind.UntuckFoot, "Legs & feet", "Free a tucked foot", "Slide your foot out from under your thigh", 30, true),
        new(ReminderKind.KneeSpace, "Legs & feet", "Leave room behind knees", "Leave a small gap at the seat edge", 90, false),
        new(ReminderKind.SeatHeight, "Legs & feet", "Check seat height", "Adjust the seat to support your thighs", 90, false),
        new(ReminderKind.AnklePumps, "Legs & feet", "Move your ankles", "Gently lift your toes, then your heels", 45, true),

        new(ReminderKind.MouseReach, "Desk setup", "Bring the mouse closer", "Keep your mouse near the keyboard", 60, false),
        new(ReminderKind.KeyboardReach, "Desk setup", "Bring the keyboard closer", "Keep the keys within easy reach", 60, false),
        new(ReminderKind.ScreenCenter, "Desk setup", "Center the screen", "Move your main screen in front of you", 90, false),
        new(ReminderKind.ScreenHeight, "Desk setup", "Check screen height", "Try the top of the screen near eye level", 90, false),
        new(ReminderKind.ScreenDistance, "Desk setup", "Check viewing distance", "Try about an arm’s length from the screen", 90, false),
        new(ReminderKind.Documents, "Desk setup", "Raise your notes", "Place your notes beside the screen", 90, false),

        new(ReminderKind.Blink, "Eyes & breaks", "Blink", "Close your eyes gently", 10, true),
        new(ReminderKind.Distance, "Eyes & breaks", "Look away", "Focus on something far away", 20, true),
        new(ReminderKind.Stand, "Eyes & breaks", "Stand up", "Stand or change position", 60, true),
        new(ReminderKind.Walk, "Eyes & breaks", "Take a few steps", "Step away for a short walk", 60, true),
        new(ReminderKind.Water, "Eyes & breaks", "Drink water", "Take a sip of water", 90, false),
    ]);

    public static IReadOnlyList<string> Groups { get; } = All.Select(c => c.Group).Distinct().ToArray();
    private static readonly Dictionary<ReminderKind, Cue> ByKind = All.ToDictionary(c => c.Kind);
    public static Cue Get(ReminderKind kind) => ByKind[kind];
}
