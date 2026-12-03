using System.Windows.Input;
using DatingApp.Models;
using DatingApp.Services;

namespace DatingApp.ViewModels;

/// <summary>Логика экрана входа и регистрации.</summary>
public sealed class LoginViewModel : ObservableObject
{
    private readonly AuthService _auth;

    private string _email = string.Empty;
    private string _password = string.Empty;
    private string _confirmPassword = string.Empty;
    private string _name = string.Empty;
    private string _ageText = "24";
    private string _gender = "Женщина";
    private string _city = "Москва";
    private string _interests = string.Empty;
    private string _bio = string.Empty;
    private string _lookingFor = "Серьёзные отношения";
    private string _errorMessage = string.Empty;
    private bool _isRegisterMode;

    public LoginViewModel(AuthService auth)
    {
        _auth = auth;

        Genders = ["Женщина", "Мужчина", "Другое"];
        LookingForOptions = ["Серьёзные отношения", "Дружба", "Общение"];
        LoginCommand = new RelayCommand(Login);
        RegisterCommand = new RelayCommand(Register);
        SubmitCommand = new RelayCommand(Submit);
        DemoLoginCommand = new RelayCommand(DemoLogin);
        ToggleModeCommand = new RelayCommand(ToggleMode);
    }

    public event Action<User>? LoginSucceeded;

    public IReadOnlyList<string> Genders { get; }

    public IReadOnlyList<string> LookingForOptions { get; }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set => SetProperty(ref _confirmPassword, value);
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string AgeText
    {
        get => _ageText;
        set => SetProperty(ref _ageText, value);
    }

    public string Gender
    {
        get => _gender;
        set => SetProperty(ref _gender, value);
    }

    public string City
    {
        get => _city;
        set => SetProperty(ref _city, value);
    }

    public string Interests
    {
        get => _interests;
        set => SetProperty(ref _interests, value);
    }

    public string Bio
    {
        get => _bio;
        set => SetProperty(ref _bio, value);
    }

    public string LookingFor
    {
        get => _lookingFor;
        set => SetProperty(ref _lookingFor, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool IsRegisterMode
    {
        get => _isRegisterMode;
        private set
        {
            if (SetProperty(ref _isRegisterMode, value))
            {
                OnPropertyChanged(nameof(IsLoginMode));
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(Subtitle));
                OnPropertyChanged(nameof(SubmitText));
                OnPropertyChanged(nameof(ModeHint));
                OnPropertyChanged(nameof(ModeLink));
                ErrorMessage = string.Empty;
            }
        }
    }

    public bool IsLoginMode => !IsRegisterMode;

    public string Title => IsRegisterMode ? "Создайте анкету" : "С возвращением";

    public string Subtitle => IsRegisterMode
        ? "Несколько деталей — и вы в игре."
        : "Войдите, чтобы продолжить поиск своего человека.";

    public string SubmitText => IsRegisterMode ? "Зарегистрироваться" : "Войти";
    public string ModeHint => IsRegisterMode ? "Уже есть аккаунт?" : "Ещё нет аккаунта?";
    public string ModeLink => IsRegisterMode ? "Войти" : "Создать анкету";

    public ICommand LoginCommand { get; }
    public ICommand RegisterCommand { get; }
    public ICommand SubmitCommand { get; }
    public ICommand DemoLoginCommand { get; }
    public ICommand ToggleModeCommand { get; }

    private void Submit()
    {
        if (IsRegisterMode)
        {
            Register();
        }
        else
        {
            Login();
        }
    }

    private void Login()
    {
        var result = _auth.Login(Email, Password);
        HandleResult(result);
    }

    private void Register()
    {
        if (!int.TryParse(AgeText, out var age))
        {
            ErrorMessage = "Укажите возраст числом.";
            return;
        }

        if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
        {
            ErrorMessage = "Пароли не совпадают.";
            return;
        }

        var result = _auth.Register(Name, Email, Password, age, Gender, City, Interests, Bio, LookingFor);
        HandleResult(result);
    }

    private void DemoLogin()
    {
        var result = _auth.DemoLogin();
        HandleResult(result);
    }

    private void ToggleMode()
    {
        IsRegisterMode = !IsRegisterMode;
        ErrorMessage = string.Empty;
    }

    private void HandleResult(AuthResult result)
    {
        if (!result.Success || result.User is null)
        {
            ErrorMessage = result.Error;
            return;
        }

        ErrorMessage = string.Empty;
        LoginSucceeded?.Invoke(result.User);
    }
}
