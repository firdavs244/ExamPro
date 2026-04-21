namespace ExamPro.Web.Models.Domain;

public enum UserRole { Student = 0, Teacher = 1, Admin = 2 }

public enum QuestionType { SingleChoice = 0, MultipleChoice = 1, TrueFalse = 2, ShortAnswer = 3 }

public enum ExamSessionStatus { Active = 0, Completed = 1, Abandoned = 2, Violated = 3 }

public enum ViolationType
{
    TabSwitch = 0,
    FocusLoss = 1,
    FaceNotDetected = 2,
    MultipleFaces = 3,
    FullscreenExit = 4,
    CopyPaste = 5,
    RightClick = 6,
    KeyboardShortcut = 7,
    NetworkDisconnect = 8
}
