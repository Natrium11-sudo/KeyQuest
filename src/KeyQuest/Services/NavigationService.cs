namespace KeyQuest;

public enum Route
{
    Dashboard,
    Library,
    Learn,
    Cards,
    Quiz,
    Drill,
    Stats,
    Settings
}

public static class NavigationService
{
    public static void Go(Route route, object? parameter = null) =>
        App.MainWindow?.NavigateRoute(route, parameter);
}
