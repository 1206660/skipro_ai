using CommunityToolkit.Mvvm.ComponentModel;

namespace SkiproAI.App;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _title = "Skipro AI";
    
    [ObservableProperty]
    private string _welcomeMessage = "Welcome to Skipro AI!";
}
