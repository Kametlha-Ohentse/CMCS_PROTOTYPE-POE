using System.Collections.Generic; // Required for List<T>
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using System.IO;
using System; // Required for EventHandler in ICommand

namespace CMCS_Prototype
{
    // The main window class that interacts with the XAML
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            // InitializeComponent() is typically called here, but is omitted in your provided code block.
            // Assuming InitializeComponent() exists and is working in your actual file.
            // InitializeComponent(); 

            // Set the ViewModel as the DataContext for the window
            this.DataContext = new MainViewModel();
        }
    }

    // ===============================================================
    // *** NEW: UserCredentials Model (Fixes CS0246) ***
    // ===============================================================
    public class UserCredentials : ObservableObject
    {
        private string _firstName;
        public string FirstName
        {
            get => _firstName;
            set { _firstName = value; OnPropertyChanged(); }
        }

        private string _lastName;
        public string LastName
        {
            get => _lastName;
            set { _lastName = value; OnPropertyChanged(); }
        }

        private string _uniqueId;
        public string UniqueId
        {
            get => _uniqueId;
            set { _uniqueId = value; OnPropertyChanged(); }
        }
    }
    // ===============================================================

    public class MainViewModel : ObservableObject
    {
        // *** NEW PROPERTY FOR USER INPUTS ***
        public UserCredentials LoginInput { get; set; }

        // Collections for DataGrids (Feature 4 for Lecturer, Feature 2 for Admin)
        public ObservableCollection<Claim> PastClaims { get; set; }
        public ObservableCollection<Claim> PendingClaims { get; set; }

        // Property bound to the "Submit New Claim" form (Feature 1)
        private Claim _newClaim;
        public Claim NewClaim
        {
            get => _newClaim;
            set { _newClaim = value; OnPropertyChanged(); }
        }

        // Commands (Bound to buttons in XAML)
        public ICommand SubmitClaimCommand { get; private set; } // Feature 1
        public ICommand ApproveCommand { get; private set; }     // Feature 2
        public ICommand RejectCommand { get; private set; }      // Feature 2
        public ICommand UploadDocumentCommand { get; private set; } // Feature 3

        // *** NEW COMMAND: Simulate User Login/Identification ***
        public ICommand IdentifyUserCommand { get; private set; }

        // Mock Data Fields
        private Lecturer currentLecturer = new Lecturer
        {
            LecturerId = 1,
            Name = "Alice Johnson",
            HourlyRate = 250.00,
            FirstName = "Alice", // Updated
            LastName = "Johnson",  // Updated
            UniqueId = "IC456"     // Updated
        };
        private int nextClaimId = 1005;

        public MainViewModel()
        {
            // *** Initialize the new input property (Requires UserCredentials definition) ***
            LoginInput = new UserCredentials();

            // Initialize Commands
            IdentifyUserCommand = new RelayCommand(IdentifyUser); // *** NEW command initialization ***
            SubmitClaimCommand = new RelayCommand(SubmitClaim);
            ApproveCommand = new RelayCommand<Claim>(ApproveClaim);
            RejectCommand = new RelayCommand<Claim>(RejectClaim);
            UploadDocumentCommand = new RelayCommand(UploadDocument);


            // Initialize new claim object for form binding
            // Lecturer's hourly rate is automatically applied
            NewClaim = new Claim { LecturerId = currentLecturer.LecturerId, HourlyRate = currentLecturer.HourlyRate };

            // Mock Data Initialization
            InitializeMockData();
        }

        private void IdentifyUser(object parameter)
        {
            // Simple mock identification logic (can be expanded to check a database)
            if (LoginInput.FirstName == currentLecturer.FirstName &&
                LoginInput.LastName == currentLecturer.LastName &&
                LoginInput.UniqueId == currentLecturer.UniqueId)
            {
                MessageBox.Show($"Identification successful. Welcome, {LoginInput.FirstName}.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                // In a real application, this would enable the main tabs.
            }
            else
            {
                MessageBox.Show("Identification failed. Please check your details.", "Login Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void InitializeMockData()
        {
            // Lecturer Past Claims (Feature 4)
            PastClaims = new ObservableCollection<Claim>
            {
                new Claim { ClaimId = 1001, LecturerName = currentLecturer.Name, MonthYear = "Sep 2025", HoursWorked = 20, HourlyRate = 250, Status = "Pending", Documents = new List<ClaimDocument> { new ClaimDocument { FileName = "Contract.pdf" } } },
                new Claim { ClaimId = 1002, LecturerName = currentLecturer.Name, MonthYear = "Aug 2025", HoursWorked = 19.4, HourlyRate = 250, Status = "Approved" }
            };

            // Administrator Pending Claims (Feature 2)
            PendingClaims = new ObservableCollection<Claim>
            {
                new Claim { ClaimId = 1003, LecturerName = "John Doe", MonthYear = "Oct 2025", HoursWorked = 21, HourlyRate = 200, Status = "Pending" },
                new Claim { ClaimId = 1004, LecturerName = "Jane Smith", MonthYear = "Oct 2025", HoursWorked = 18, HourlyRate = 300, Status = "Pending" }
            };

            // Add the current lecturer's pending claims to the Admin view (Mocking DB view)
            var lecturerPending = PastClaims.Where(c => c.Status == "Pending" && c.LecturerId == currentLecturer.LecturerId).ToList();
            foreach (var claim in lecturerPending)
            {
                PendingClaims.Add(claim);
            }
        }

        // ===============================================================
        // Feature 1: Claim Submission Logic
        // ===============================================================
        private void SubmitClaim(object parameter)
        {
            // Simple validation check
            if (NewClaim.HoursWorked <= 0 || string.IsNullOrWhiteSpace(NewClaim.MonthYear))
            {
                MessageBox.Show("Please enter valid hours worked and month/year.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 1. Create a new, permanent claim object
            var newSubmission = new Claim
            {
                ClaimId = nextClaimId++,
                LecturerId = NewClaim.LecturerId,
                LecturerName = currentLecturer.Name,
                MonthYear = NewClaim.MonthYear,
                HoursWorked = NewClaim.HoursWorked,
                HourlyRate = NewClaim.HourlyRate,
                AdditionalNotes = NewClaim.AdditionalNotes,
                Status = "Pending", // Always starts as Pending
                Documents = NewClaim.Documents.ToList()
            };

            // 2. Add to both tracking lists
            PastClaims.Add(newSubmission);      // Lecturer Dashboard (Feature 4)
            PendingClaims.Add(newSubmission);   // Admin Dashboard (Feature 2)

            // 3. Reset the form for a new submission
            NewClaim = new Claim { LecturerId = currentLecturer.LecturerId, HourlyRate = currentLecturer.HourlyRate };
            OnPropertyChanged(nameof(NewClaim));

            MessageBox.Show($"Claim {newSubmission.ClaimId} submitted successfully.\nTotal Amount: R{newSubmission.TotalAmount:N2}", "Submission Successful");
        }

        // ===============================================================
        // Feature 3: Document Upload (Mock)
        // ===============================================================
        private void UploadDocument(object parameter)
        {
            // Set limits based on requirements (e.g., max 5 documents)
            if (NewClaim.Documents.Count >= 5)
            {
                MessageBox.Show("Maximum of 5 documents allowed per claim.", "Limit Reached", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OpenFileDialog openFileDialog = new OpenFileDialog();

            // Set filter for required file types
            openFileDialog.Filter = "Claim Documents (*.pdf;*.docx;*.xlsx)|*.pdf;*.docx;*.xlsx";
            openFileDialog.Multiselect = true; // Allow multiple files to be selected at once

            if (openFileDialog.ShowDialog() == true)
            {
                foreach (string filePath in openFileDialog.FileNames)
                {
                    // Check if file size exceeds the 5MB limit (1024 * 1024 * 5 bytes)
                    FileInfo fileInfo = new FileInfo(filePath);
                    if (fileInfo.Length > 5242880)
                    {
                        MessageBox.Show($"File '{System.IO.Path.GetFileName(filePath)}' exceeds the 5MB limit and was not added.", "File Too Large", MessageBoxButton.OK, MessageBoxImage.Error);
                        continue;
                    }

                    // Add the selected document metadata to the NewClaim object
                    NewClaim.Documents.Add(new ClaimDocument
                    {
                        FileName = System.IO.Path.GetFileName(filePath),
                        FilePath = filePath
                    });
                }

                // Notify the UI that the document count has changed, updating the TextBlock
                OnPropertyChanged(nameof(NewClaim));

                MessageBox.Show($"{NewClaim.Documents.Count} document(s) attached and ready for submission.", "Document Upload Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }


        // ===============================================================
        // Feature 2 & 4: Approval/Rejection and Status Update
        // ===============================================================
        private void ApproveClaim(Claim claimToApprove)
        {
            UpdateClaimStatus(claimToApprove, "Approved", "approved successfully.");
        }

        private void RejectClaim(Claim claimToReject)
        {
            UpdateClaimStatus(claimToReject, "Rejected", "rejected.");
        }

        private void UpdateClaimStatus(Claim claim, string newStatus, string message)
        {
            if (claim == null) return;

            // 1. Update the status on the object (Feature 4 - Real-Time Tracking)
            claim.Status = newStatus;

            // 2. Remove the claim from the administrator's Pending list (Feature 2)
            PendingClaims.Remove(claim);

            MessageBox.Show($"Claim {claim.ClaimId} was {message}", "Action Complete");
        }
    }

    // Base class to implement INotifyPropertyChanged for data binding updates
    public class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class Lecturer
    {
        public int LecturerId { get; set; }
        public string Name { get; set; } // Existing property (Full Name)
        public double HourlyRate { get; set; }

        // *** NEW PROPERTIES FOR IDENTIFICATION ***
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string UniqueId { get; set; } // e.g., EmployeeNumber or IC Number
    }

    public class ClaimDocument
    {
        public string FileName { get; set; }
        public string FilePath { get; set; } // Placeholder for secure storage path
    }

    public class Claim : ObservableObject
    {
        public int ClaimId { get; set; }
        public int LecturerId { get; set; }
        public string LecturerName { get; set; }
        public string MonthYear { get; set; }
        public double HoursWorked { get; set; }
        public double HourlyRate { get; set; }

        // Calculated property for the DataGrid (TotalAmount)
        public double TotalAmount => HoursWorked * HourlyRate;

        // Status property (Feature 4 tracking) must use backing field to call OnPropertyChanged
        private string _status = "Pending";
        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }

        public string AdditionalNotes { get; set; }
        public List<ClaimDocument> Documents { get; set; } = new List<ClaimDocument>();
    }


    public class StatusToColorConverter : IValueConverter
    {
        // Converts the status string to a SolidColorBrush
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string status)
            {
                switch (status.ToLowerInvariant())
                {
                    case "approved":
                        // Green (Success color)
                        return new SolidColorBrush(Color.FromRgb(40, 167, 69));
                    case "pending":
                        // Orange/Yellow (Warning color)
                        return new SolidColorBrush(Color.FromRgb(255, 193, 7));
                    case "rejected":
                        // Red (Danger color)
                        return new SolidColorBrush(Color.FromRgb(220, 53, 69));
                    default:
                        // Grey for unknown status
                        return new SolidColorBrush(Color.FromRgb(108, 117, 125));
                }
            }
            return Brushes.Transparent;
        }

        // Not used for this one-way binding
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Basic implementation of ICommand
    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        public event EventHandler CanExecuteChanged { add { CommandManager.RequerySuggested += value; } remove { CommandManager.RequerySuggested -= value; } }
        public RelayCommand(Action<object> execute) => _execute = execute;
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _execute(parameter);
    }

    // Generic implementation for commands that accept a specific type of parameter (like a Claim object)
    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T> _execute;
        public event EventHandler CanExecuteChanged { add { CommandManager.RequerySuggested += value; } remove { CommandManager.RequerySuggested -= value; } }
        public RelayCommand(Action<T> execute) => _execute = execute;
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _execute((T)parameter);
    }
}