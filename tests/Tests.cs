using PasswordReminder;

// Fake phrases only.
int failures = 0;
var now = new DateTime(2030, 1, 10, 21, 30, 0);

// SHA-256("abc") starts with BA78, SHA-256("é" in UTF-8) with 4A99.
Check("fingerprint keeps 2 bytes", Fingerprint.Compute("abc"), "BA78");
Check("fingerprint uses UTF-8", Fingerprint.Compute("é"), "4A99");
Check("a typo changes the fingerprint", Fingerprint.Compute("fake phrase") != Fingerprint.Compute("fake phrasd"), true);

State fresh = Schedule.Enroll("BA78", now, 9);
Check("first reminder after 10 minutes", fresh.NextDue, now.AddMinutes(10));

State state = Schedule.AfterSuccess(fresh, now);
Check("then the next day at 9", (state.Level, state.Streak, state.NextDue), (Level.Daily, 1, new DateTime(2030, 1, 11, 9, 0, 0)));

state = Succeed(fresh, 6);
Check("6 successes stay daily", (state.Level, state.Streak), (Level.Daily, 6));
state = Succeed(state, 1);
Check("7th goes weekly", (state.Level, state.Streak, state.NextDue), (Level.Weekly, 0, new DateTime(2030, 1, 17, 9, 0, 0)));
state = Succeed(state, 4);
Check("4 more go monthly", (state.Level, state.Streak, state.NextDue), (Level.Monthly, 0, new DateTime(2030, 2, 10, 9, 0, 0)));
state = Succeed(state, 3);
Check("3 more go quarterly", (state.Level, state.Streak, state.NextDue), (Level.Quarterly, 0, new DateTime(2030, 4, 10, 9, 0, 0)));
Check("quarterly is the last level", Succeed(state, 20).Level, Level.Quarterly);

Check("2 failures are forgiven", Succeed(state with { FailedAttempts = 2 }, 1).Level, Level.Quarterly);
State back = Succeed(state with { FailedAttempts = 3 }, 1);
Check("3 failures step back", (back.Level, back.Streak, back.FailedAttempts), (Level.Monthly, 0, 0));
back = Succeed(fresh with { Streak = 5, FailedAttempts = 4 }, 1);
Check("daily cannot step back, streak restarts", (back.Level, back.Streak), (Level.Daily, 0));

string directory = Directory.CreateTempSubdirectory("PasswordReminderTests").FullName;
try
{
    var store = new StateStore(directory);
    Check("no file means not enrolled", store.Load(), null);
    store.Save(state);
    Check("state survives a round trip", store.Load(), state);
    File.WriteAllText(Path.Combine(directory, "state.json"), "{ broken");
    Check("broken file means not enrolled", store.Load(), null);
}
finally
{
    Directory.Delete(directory, recursive: true);
}

Console.WriteLine(failures == 0 ? "All tests passed." : $"{failures} test(s) failed.");
return failures;

State Succeed(State from, int times)
{
    for (int i = 0; i < times; i++) from = Schedule.AfterSuccess(from, now);
    return from;
}

void Check<T>(string name, T actual, T expected)
{
    bool ok = EqualityComparer<T>.Default.Equals(actual, expected);
    if (!ok) failures++;
    Console.WriteLine(ok ? $"ok    {name}" : $"FAIL  {name}: got {actual}, expected {expected}");
}
