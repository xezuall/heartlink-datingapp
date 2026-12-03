using System.Net.Mail;
using System.Windows.Input;
using DatingApp.Models;
using DatingApp.Services;

namespace DatingApp.ViewModels;

/// <summary>Просмотр и редактирование собственной анкеты.</summary>
public sealed class ProfileViewModel : ObservableObject
{
    private readonly ProfileService _profiles;
    private readonly IFileDialogService _fileDialogs;
    private readonly User _user;

    private string _name;
    private string _email;
    private string _ageText;
    private string _gender;
    private string _city;
    private string _interests;
    private string _bio;
    private string _lookingFor;
    private string _statusMessage = string.Empty;
    private string _errorMessage = string.Empty;

    public ProfileViewModel(ProfileService profiles, IFileDialogService fileDialogs, User user)
    {
        _profiles = profiles;
        _fileDialogs = fileDialogs;
        _user = user;

        _name = user.Name;
        _email = user.Email;
        _ageText = user.Age.ToString();
        _gender = string.IsNullOrWhiteSpace(user.Gender) ? "Другое" : user.Gender;
        _city = user.City;
        _interests = user.Interests;
        _bio = user.Bio;
        _lookingFor = string.IsNullOrWhiteSpace(user.LookingFor)
            ? "Серьёзные отношения"
            : user.LookingFor;

        Genders = ["Женщина", "Мужчина", "Другое"];
        LookingForOptions = ["Серьёзные отношения", "Дружба", "Общение"];
        SaveCommand = new RelayCommand(Save);
        UploadPhotoCommand = new RelayCommand(UploadPhoto);
        LogoutCommand = new RelayCommand(() => LogoutRequested?.Invoke());
    }

    public event Action? ProfileSaved;
    public event Action? LogoutRequested;

    public IReadOnlyList<string> Genders { get; }

    public IReadOnlyList<string> LookingForOptions { get; }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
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

    public string PhotoPath => _user.PhotoPath;

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatus));
            }
        }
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

    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public ICommand SaveCommand { get; }
    public ICommand UploadPhotoCommand { get; }
    public ICommand LogoutCommand { get; }

    private void Save()
    {
        StatusMessage = string.Empty;
        ErrorMessage = string.Empty;

        var name = Name.Trim();
        var email = Email.Trim().ToLowerInvariant();
        var city = City.Trim();

        if (name.Length < 2)
        {
            ErrorMessage = "Имя должно содержать минимум 2 символа.";
            return;
        }

        if (!int.TryParse(AgeText, out var age) || age is < 18 or > 99)
        {
            ErrorMessage = "Возраст должен быть числом от 18 до 99.";
            return;
        }

        if (!MailAddress.TryCreate(email, out _))
        {
            ErrorMessage = "Введите корректный email.";
            return;
        }

        if (city.Length == 0)
        {
            ErrorMessage = "Укажите город.";
            return;
        }

        if (_profiles.IsEmailTaken(email, _user.Id))
        {
            ErrorMessage = "Этот email уже используется другой анкетой.";
            return;
        }

        try
        {
            _user.Name = name;
            _user.Email = email;
            _user.Age = age;
            _user.Gender = Gender;
            _user.City = city;
            _user.Interests = Interests.Trim();
            _user.Bio = Bio.Trim();
            _user.LookingFor = LookingFor;

            _profiles.Save(_user);

            Name = name;
            Email = email;
            City = city;
            Interests = _user.Interests;
            Bio = _user.Bio;

            StatusMessage = "Изменения сохранены ✅";
            ProfileSaved?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не удалось сохранить профиль: {ex.Message}";
        }
    }

    private void UploadPhoto()
    {
        StatusMessage = string.Empty;
        ErrorMessage = string.Empty;

        var source = _fileDialogs.PickImage();
        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        try
        {
            _profiles.SavePhoto(_user, source);
            OnPropertyChanged(nameof(PhotoPath));
            StatusMessage = "Фото обновлено ✅";
            ProfileSaved?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не удалось загрузить фото: {ex.Message}";
        }
    }
}
