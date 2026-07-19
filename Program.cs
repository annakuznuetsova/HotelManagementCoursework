using System;
using HotelManagementSystem.Models;
using HotelManagementSystem.Repositories;
using HotelManagementSystem.Services;
using Npgsql;

class Program
{
    static void Main()
    {
        const string connectionString = "Host=127.0.0.1;Port=5433;Username=postgres;Password=1cArn_ivalxfeib9;Database=hotelmanagement";

        IPricingStrategy pricingStrategy = new DiscountPriceStrategy(); 
        IRoomFactory roomFactory = new StandardRoomFactory();

        var customerRepo = new CustomerRepository(connectionString);
        var roomRepo = new RoomRepository(connectionString, roomFactory);
        //var housekeepingRepo = new HousekeepingRepository(connectionString);
        var bookingRepo = new BookingRepository(connectionString);
        var realPaymentProcessor = new RealPaymentProcessor(bookingRepo);
        var paymentProxy = new PaymentProxy(realPaymentProcessor, bookingRepo);
        var facilityRepo = new FacilityRepository(connectionString);
        var employeeRepo = new EmployeeRepository(connectionString);
        var maidEmployees = employeeRepo.GetEmployeesByRole("Maid");

        IFacilityAnalyticsService facilityAnalyticsService = new FacilityAnalyticsService(facilityRepo);

        List<Maid> maids = maidEmployees
            .Select(m => new Maid(
                m.EmployeeID,
                $"{m.FirstName} {m.LastName}"
            ))
            .ToList();

        IHousekeepingOptimizationService optimizationService = new HousekeepingOptimizationService(maids);

        var housekeepingRepo = new HousekeepingRepository(connectionString, optimizationService);

        var dynamicPricingService =
            new DynamicPricingService(
            roomRepo,
            bookingRepo);

        dynamicPricingService.CalculateDynamicPrice(
            3,
            1,
            DateTime.Today,
            DateTime.Today.AddDays(10));

        IBookingService bookingService = new BookingService(
            connectionString,
            bookingRepo,
            roomRepo,
            housekeepingRepo,
            customerRepo,
            dynamicPricingService,
            pricingStrategy,
            paymentProxy
        );

        IRevenueForecastingService revenueForecastingService = new RevenueForecastingService(bookingRepo, roomRepo);

        bookingService = new LateCheckOutDecorator(bookingService);
        bookingService = new EarlyCheckInDecorator(bookingService);

        roomRepo.RefreshRooms();

        Console.WriteLine($"Welcome to {HotelManager.Instance.HotelName}!");

        string? roleChoice;
        while (true)
        {
            do
            {
                Console.WriteLine();
                Console.ResetColor();
                Console.WriteLine("Please choose your role:");
                Console.WriteLine("1. Admin");
                Console.WriteLine("2. Customer");
                Console.WriteLine("3. Exit");
                Console.Write("Enter choice: ");
                roleChoice = Console.ReadLine()?.Trim();

                if (roleChoice != "1" && roleChoice != "2" && roleChoice != "3")
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("\nInvalid choice! Please enter 1 for Admin or 2 for Customer or 3 to exist the application.");
                    Console.ResetColor();
                }
            } while (roleChoice != "1" && roleChoice != "2" && roleChoice != "3");

            bool isAdmin = false;
            int? customerId = null;

            if (roleChoice == "1")
            {
                const int maxAttempts = 3;
                int attempts = 0;

                while (attempts < maxAttempts)
                {
                    Console.Write("Enter Admin Password: ");
                    string adminPassword = ReadPassword();

                    if (customerRepo.AuthenticateAdmin(adminPassword))
                    {
                        isAdmin = true;
                        Console.WriteLine("Admin Login Successful!");
                        break;
                    }
                    else
                    {
                        attempts++;
                        int remainingAttempts = maxAttempts - attempts;

                        if (remainingAttempts > 0)
                        {
                            Console.WriteLine($"Incorrect Admin Password! {remainingAttempts} attempts remaining.");
                        }
                        else
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine("Too many failed attempts. Please wait 1 minute before retrying.");
                            Console.ResetColor();
                            System.Threading.Thread.Sleep(60000);
                            return;
                        }
                    }
                }
            }
            else if (roleChoice == "3")
            {
                Console.WriteLine("Goodbye!");
                return;
            }

            while (true)
            {
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Console.WriteLine("\nHotel Management System");
                if (isAdmin)
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine("1. Register New Customer");
                    Console.WriteLine("2. View All Customers");
                    Console.WriteLine("3. Add Room");
                    Console.WriteLine("4. Update Room");
                    Console.WriteLine("5. Delete Room");
                    Console.WriteLine("6. View Rooms");
                    Console.WriteLine("7. Book a Room for Customer");
                    Console.WriteLine("8. View All Bookings");
                    Console.WriteLine("9. View Unpaid Bookings");
                    Console.WriteLine("10. View Overdue Check-Outs");
                    Console.WriteLine("11. Process Payment");
                    Console.WriteLine("12. Clean Room");
                    Console.WriteLine("13. View Maid Statuses");
                    Console.WriteLine("14. Order Supplies");
                    Console.WriteLine("15. View Supply Orders");
                    Console.WriteLine("16. View Customer Reviews");
                    Console.WriteLine("17. View Facilities");
                    Console.WriteLine("18. Add Facility");
                    Console.WriteLine("19. View Revenue Forecast");
                    Console.WriteLine("20. Facility Usage Analytics");
                    Console.WriteLine("21. Record Facility Usage");
                    Console.WriteLine("22. Log Out");
                    Console.WriteLine("23. Exit Program");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("1. Register");
                    Console.WriteLine("2. Log in"); 
                    Console.WriteLine("3. View Available Rooms");
                    Console.WriteLine("4. View Facilities");
                    Console.WriteLine("5. Book Room");
                    Console.WriteLine("6. Cancel Booking");
                    Console.WriteLine("7. Check-In");
                    Console.WriteLine("8. Check-Out");
                    Console.WriteLine("9. Leave a Review");
                    Console.WriteLine("10. View Profile");
                    Console.WriteLine("11. Delete Account");
                    Console.WriteLine("12. Make a Payment");
                    Console.WriteLine("13. Log Out");
                    Console.WriteLine("14. Exit Program");
                }

                Console.Write("Choose an option: ");
                string? choice = Console.ReadLine()!.Trim();
                Console.WriteLine();
                if (isAdmin)
                {
                    switch (choice)
                    {
                        case "1": 
                            RegisterNewCustomer(customerRepo); 
                            break;
                        case "2":
                            var allCustomers = customerRepo.GetAllCustomers();
                            if (allCustomers.Count == 0)
                            {
                                Console.WriteLine("No customers found.");
                            }
                            else
                            {
                                Console.WriteLine("============================ LIST OF ALL CUSTOMERS ============================");
                                Console.WriteLine($"{"ID",-5} {"Name",-25} {"Email",-35} {"Discount",-10}");
                                Console.WriteLine(new string('-', 79));

                                foreach (var customer in allCustomers)
                                {
                                    string fullName = $"{customer.FirstName} {customer.LastName}";
                                    Console.WriteLine($"{customer.CustomerID,-5} {fullName,-25} {customer.Email,-35} {customer.Discount + "%",-10}");
                                }
                            }
                            break;
                        case "3": 
                            AddRoom(roomRepo); 
                            break;
                        case "4":
                            Console.Write("Enter Room ID to update: ");
                            if (!int.TryParse(Console.ReadLine(), out int updateRoomId))
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine("Invalid Room ID. Please enter a valid number.");
                                Console.ResetColor();
                                break;
                            }

                            var roomToUpdate = roomRepo.GetRoomById(updateRoomId);
                            if (roomToUpdate == null)
                            {
                                Console.WriteLine("Room not found!");
                                break;
                            }

                            Console.WriteLine($"Current Price: ${roomToUpdate.Price}");
                            Console.Write("Enter new price (or press Enter to keep unchanged): ");
                            string? priceInput = Console.ReadLine();
                            if (!string.IsNullOrWhiteSpace(priceInput) && decimal.TryParse(priceInput, out decimal newPrice))
                            {
                                roomToUpdate.Price = newPrice;
                            }

                            Console.WriteLine($"Current Availability: {(roomToUpdate.IsAvailable ? "Available" : "Not Available")}");
                            Console.Write("Is the room available? (yes/no, or press Enter to keep unchanged): ");
                            string? availabilityInput = Console.ReadLine()?.Trim().ToLower();
                            if (availabilityInput == "yes") roomToUpdate.IsAvailable = true;
                            else if (availabilityInput == "no") roomToUpdate.IsAvailable = false;

                            Console.WriteLine($"Current Maintenance Status: {(roomToUpdate.IsUnderMaintenance ? "Under Maintenance" : "Operational")}");
                            Console.Write("Is the room under maintenance? (yes/no, or press Enter to keep unchanged): ");
                            string? maintenanceInput = Console.ReadLine()?.Trim().ToLower();
                            if (maintenanceInput == "yes") roomToUpdate.IsUnderMaintenance = true;
                            else if (maintenanceInput == "no") roomToUpdate.IsUnderMaintenance = false;

                            Console.WriteLine($"Current Bed Type: {roomToUpdate.BedType}");
                            Console.Write("Enter new bed type (Single, Double, Queen, King, or press Enter to keep unchanged): ");
                            string? bedTypeInput = Console.ReadLine();
                            if (!string.IsNullOrWhiteSpace(bedTypeInput) && Enum.TryParse(bedTypeInput, true, out BedType newBedType))
                            {
                                roomToUpdate.BedType = newBedType;
                            }

                            Console.WriteLine($"Current Smoking Policy: {roomToUpdate.SmokingPolicy}");
                            Console.Write("Enter new smoking policy (Smoking, Non-smoking, or press Enter to keep unchanged): ");
                            string? smokingPolicyInput = Console.ReadLine();
                            if (!string.IsNullOrWhiteSpace(smokingPolicyInput))
                            {
                                roomToUpdate.SmokingPolicy = smokingPolicyInput;
                            }

                            Console.WriteLine($"Current Pet Policy: {(roomToUpdate.AllowsPets ? "Allows Pets" : "No Pets Allowed")}");
                            Console.Write("Does the room allow pets? (yes/no, or press Enter to keep unchanged): ");
                            string? petInput = Console.ReadLine()?.Trim().ToLower();
                            if (petInput == "yes") roomToUpdate.AllowsPets = true;
                            else if (petInput == "no") roomToUpdate.AllowsPets = false;

                            roomRepo.UpdateRoom(roomToUpdate);
                            break;
                        case "5":
                            Console.Write("Enter Room ID to delete: ");
                            if (!int.TryParse(Console.ReadLine(), out int deleteRoomId))
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine("Invalid Room ID. Please enter a valid number.");
                                Console.ResetColor();
                                break;
                            }

                            var roomToDelete = roomRepo.GetRoomById(deleteRoomId);
                            if (roomToDelete == null)
                            {
                                Console.WriteLine("Room not found!");
                                break;
                            }

                            Console.Write("Are you sure you want to delete Room " + deleteRoomId + "? (yes/no): ");
                            if (Console.ReadLine()?.Trim().ToLower() != "yes")
                            {
                                Console.WriteLine("Deletion canceled.");
                                break;
                            }

                            roomRepo.DeleteRoom(deleteRoomId);
                            break;
                        case "6": 
                            ViewRooms(roomRepo); 
                            break;
                        case "7":
                            int tempCustomerId;
                            Console.Write("Enter Customer ID: ");
                            if (!int.TryParse(Console.ReadLine(), out tempCustomerId) || tempCustomerId <= 0)
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine("Invalid Customer ID. Please enter a valid number.");
                                Console.ResetColor();
                                break;
                            }
                            customerId = tempCustomerId;

                            Console.Write("Enter Room ID: ");
                            if (!int.TryParse(Console.ReadLine(), out int roomId) || roomId <= 0)
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine("Invalid Room ID. Please enter a valid number.");
                                Console.ResetColor();
                                break;
                            }

                            Console.Write("Enter Check-in Date (YYYY-MM-DD): ");
                            if (!DateTime.TryParseExact(Console.ReadLine(), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out DateTime checkIn))
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine("Invalid date format. Please enter a valid date in YYYY-MM-DD format.");
                                Console.ResetColor();
                                break;
                            }

                            Console.Write("Enter Check-out Date (YYYY-MM-DD): ");
                            if (!DateTime.TryParseExact(Console.ReadLine(), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out DateTime checkOut))
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine("Invalid date format. Please enter a valid date in YYYY-MM-DD format.");
                                Console.ResetColor();
                                break;
                            }

                            if (checkOut <= checkIn)
                            {
                                Console.WriteLine("Check-out date must be after check-in date.");
                                break;
                            }

                            var adminBooking = bookingService.BookRoom(customerId.Value, roomId, checkIn, checkOut);

                            if (adminBooking == null)
                            {
                                Console.WriteLine("Failed to book the room.");
                            }
                            break;
                        case "8": 
                            ViewAllBookings(bookingRepo); 
                            break;
                        case "9": 
                            ViewUnpaidBookings(bookingRepo); 
                            break;
                        case "10":
                            var allBookings = bookingRepo.ViewAllBookings();
                            var overdueBookings = allBookings.Where(b => b.CheckOutDate < DateTime.Now && (b.CheckedIn || b.IsPaid)).ToList();

                            if (!overdueBookings.Any())
                            {
                                Console.WriteLine("No overdue check-outs.");
                            }
                            else
                            {
                                Console.WriteLine("Overdue Check-Outs:");
                                foreach (var booking in overdueBookings)
                                {
                                    Console.WriteLine($"    Booking ID: {booking.BookingID}, Room: {booking.RoomID}, Checkout Date: {booking.CheckOutDate}, Late Fee: ${LateCheckOutDecorator.LateCheckOutPenalty}");
                                }
                            }
                            break;
                        case "11": 
                            ProcessPayment(bookingService); 
                            break;
                        case "12":
                            Console.Write("Enter Room ID to send for cleaning: ");
                            if (!int.TryParse(Console.ReadLine(), out int roomIdToClean))
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine("Invalid Room ID. Please enter a valid number.");
                                Console.ResetColor();
                                break;
                            }

                            housekeepingRepo.MarkRoomAsDirty(roomIdToClean);
                            housekeepingRepo.CleanRoom(roomIdToClean);
                            break;

                        case "13":
                            break;
                        case "14":
                            string supplyType;
                            int quantity;

                            while (true)
                            {
                                Console.Write("Enter supply type: ");
                                supplyType = Console.ReadLine()?.Trim() ?? "";

                                if (!string.IsNullOrEmpty(supplyType))
                                {
                                    break;
                                }
                                Console.WriteLine("Supply type cannot be empty! Please enter a valid name.");
                            }

                            while (true)
                            {
                                Console.Write("Enter quantity: ");
                                string? input = Console.ReadLine()?.Trim();

                                if (!string.IsNullOrEmpty(input) && int.TryParse(input, out quantity) && quantity > 0)
                                {
                                    break;
                                }
                                Console.WriteLine("Invalid quantity! Please enter a positive number.");
                            }

                            housekeepingRepo.OrderSupplies(supplyType, quantity);
                            break;
                        case "15":
                            var orders = housekeepingRepo.ViewAllOrders();

                            if (orders.Count == 0)
                            {
                                Console.WriteLine("No supply orders found.");
                            }
                            else
                            {
                                Console.WriteLine("======================= LIST OF ALL CUSTOMERS =======================");
                                Console.WriteLine("{0,-10} | {1,-20} | {2,-10} | {3,-20}", "Order ID", "Item", "Quantity", "Ordered On");
                                Console.WriteLine(new string('-', 69));

                                foreach (var order in orders)
                                {
                                    Console.WriteLine("{0,-10} | {1,-20} | {2,-10} | {3,-20}",
                                        order.OrderID,
                                        order.SupplyType,
                                        order.Quantity,
                                        order.OrderDate.ToString("yyyy-MM-dd"));
                                }
                            }
                            break;
                        case "16":
                            ViewCustomerReviews(customerRepo); 
                            break;
                        case "17":
                            var facilities = facilityRepo.GetAllFacilities();

                            if (facilities.Count == 0)
                            {
                                Console.WriteLine("No facilities available.");
                            }
                            else
                            {
                                Console.WriteLine("{0,-10} | {1,-25}  | {2,-10}", "Facility ID", "Facility Name", "Cost Percentage");
                                Console.WriteLine(new string('-', 58));

                                foreach (var facility in facilities)
                                {
                                    Console.WriteLine("{0,-10}  | {1,-25}  | ${2,-9:F2}",
                                        facility.FacilityID,
                                        facility.Name,
                                        facility.CostPercentage);
                                }
                            }
                            break;
                        case "18":
                            string facilityName = "";
                            int costPercentage;

                            while (string.IsNullOrWhiteSpace(facilityName))
                            {
                                Console.Write("Enter Facility Name: ");
                                facilityName = Console.ReadLine()?.Trim() ?? "";
                                if (string.IsNullOrWhiteSpace(facilityName))
                                {
                                    Console.WriteLine("Facility name cannot be empty. Please enter a valid name.");
                                }
                            }

                            using (var conn = new Npgsql.NpgsqlConnection(connectionString))
                            {
                                conn.Open();

                                using (var checkCmd = new Npgsql.NpgsqlCommand(
                                    "SELECT facilityid FROM facility WHERE name = @name", conn))
                                {
                                    checkCmd.Parameters.AddWithValue("@name", facilityName);
                                    var exists = checkCmd.ExecuteScalar();

                                    if (exists != null) 
                                    {
                                        Console.ForegroundColor = ConsoleColor.Yellow;
                                        Console.WriteLine($"Facility \"{facilityName}\" already exists.");
                                        Console.ResetColor();

                                        Console.Write("Do you want to update its cost percentage? (yes/no): ");
                                        string? updateChoice = Console.ReadLine()?.Trim().ToLower();

                                        if (updateChoice == "yes" || updateChoice == "y")
                                        {
                                            while (true)
                                            {
                                                Console.Write("Enter new Cost Percentage: ");
                                                if (int.TryParse(Console.ReadLine(), out costPercentage) && costPercentage >= 0)
                                                {
                                                    using (var updateCmd = new Npgsql.NpgsqlCommand(
                                                        "UPDATE facility SET costpercentage = @cost WHERE name = @name", conn))
                                                    {
                                                        updateCmd.Parameters.AddWithValue("@cost", costPercentage);
                                                        updateCmd.Parameters.AddWithValue("@name", facilityName);
                                                        updateCmd.ExecuteNonQuery();
                                                    }
                                                    Console.WriteLine($"Facility \"{facilityName}\" updated successfully!");
                                                    break;
                                                }
                                                else
                                                {
                                                    Console.ForegroundColor = ConsoleColor.Red;
                                                    Console.WriteLine("Invalid cost percentage! Please enter a valid number.");
                                                    Console.ResetColor();
                                                }
                                            }
                                        }
                                        else
                                        {
                                            Console.WriteLine("Facility not updated. Returning to Admin Menu...");
                                        }
                                    }
                                    else 
                                    {
                                        while (true)
                                        {
                                            Console.Write("Enter Facility Cost Percentage: ");
                                            if (int.TryParse(Console.ReadLine(), out costPercentage) && costPercentage >= 0)
                                            {
                                                using (var addCmd = new Npgsql.NpgsqlCommand(
                                                    "INSERT INTO facility (name, costpercentage) VALUES (@name, @cost)", conn))
                                                {
                                                    addCmd.Parameters.AddWithValue("@name", facilityName);
                                                    addCmd.Parameters.AddWithValue("@cost", costPercentage);
                                                    addCmd.ExecuteNonQuery();
                                                }
                                                Console.WriteLine($"Facility \"{facilityName}\" added successfully!");
                                                break;
                                            }
                                            else
                                            {
                                                Console.ForegroundColor = ConsoleColor.Red;
                                                Console.WriteLine("Invalid cost percentage! Please enter a valid number.");
                                                Console.ResetColor();
                                            }
                                        }
                                    }
                                }
                            }
                            break;
                        case "19":

                            Console.WriteLine("\n=== Revenue Analytics ===");

                            DateTime previousMonth =
                                DateTime.Today.AddMonths(-1);

                            decimal previousRevenue =
                                revenueForecastingService
                                .GetRevenueForMonth(
                                    previousMonth.Year,
                                    previousMonth.Month);

                            decimal currentRevenue =
                                revenueForecastingService
                                .GetRevenueForMonth(
                                    DateTime.Today.Year,
                                    DateTime.Today.Month);

                            decimal yearlyRevenue =
                                revenueForecastingService
                                .GetRevenueForYear(
                                    DateTime.Today.Year);

                            decimal forecast =
                                revenueForecastingService
                                .ForecastNextMonthRevenue();

                            Console.WriteLine(
                                $"Previous Month Revenue: ${previousRevenue:F2}");

                            Console.WriteLine(
                                $"Current Month Revenue: ${currentRevenue:F2}");

                            Console.WriteLine(
                                $"Current Year Revenue: ${yearlyRevenue:F2}");

                            Console.WriteLine(
                                $"Forecast Next Month: ${forecast:F2}");

                            Console.WriteLine(
                                $"Report Generated: {DateTime.Now:d}");

                            break;
                        case "20":

                            Console.WriteLine(
                                "\n=== Facility Usage Analytics ===");

                            var ranking =
                                facilityAnalyticsService
                                    .GetFacilityRanking();

                            Console.WriteLine(
                                $"{"Facility",-25} {"Visits",-10}");

                            Console.WriteLine(
                                new string('-', 40));

                            foreach (var facility in ranking)
                            {
                                Console.WriteLine(
                                    $"{facility.Name,-25} {facility.UsageCount,-10}");
                            }

                            var mostPopular =
                                facilityAnalyticsService
                                    .GetMostPopularFacility();

                            var leastPopular =
                                facilityAnalyticsService
                                    .GetLeastPopularFacility();

                            Console.WriteLine();

                            Console.WriteLine(
                                $"Most Popular: {mostPopular.Name} ({mostPopular.UsageCount} visits)");

                            Console.WriteLine(
                                $"Least Popular: {leastPopular.Name} ({leastPopular.UsageCount} visits)");

                            break;
                        case "21":
                            Console.Write("Enter Facility ID: ");

                            if (int.TryParse(
                                Console.ReadLine(),
                                out int facilityId))
                            {
                                facilityAnalyticsService
                                    .RecordUsage(facilityId);
                            }

                            break;
                        case "22": Console.WriteLine("Logging out..."); goto Logout;
                        case "23": Console.WriteLine("Goodbye!"); return;
                        default: Console.WriteLine("Invalid choice. Try again."); break;
                    }
                }
                else
                {
                    switch (choice)
                    {
                        case "1":
                            customerId = RegisterNewCustomer(customerRepo);
                            if (customerId == -1) Console.WriteLine("Registration failed. Try again.");
                            else Console.WriteLine("You’re now logged in!");
                            break;
                        case "2":
                            customerId = AuthenticateExistingCustomer(customerRepo);
                            if (customerId == null)
                            {
                                Console.WriteLine("Login failed! Please try again.");
                            }
                            break;
                        case "3": 
                            ViewAvailableRooms(roomRepo); 
                            break;
                        case "4":
                            ViewFacilities(new FacilityRepository(connectionString));
                            break;
                        case "5":
                            customerId = EnsureCustomerAuthentication(customerRepo, customerId);
                            if (customerId != null) BookRoom(bookingService, customerId.Value);
                            break;
                        case "6":
                            customerId = EnsureCustomerAuthentication(customerRepo, customerId);
                            if (customerId != null) CancelBooking(bookingService, customerId.Value);
                            break;
                        case "7": 
                            customerId = EnsureCustomerAuthentication(customerRepo, customerId); 
                            if (customerId != null) CheckIn(bookingService, bookingRepo, customerId.Value); 
                            break;
                        case "8": customerId = EnsureCustomerAuthentication(customerRepo, customerId); 
                            if (customerId != null) CheckOut(bookingService, bookingRepo); 
                            break;
                        case "9":
                            customerId = EnsureCustomerAuthentication(customerRepo, customerId);
                            if (customerId != null) LeaveReview(customerRepo, customerId.Value);
                            break;
                        case "10":
                            customerId = EnsureCustomerAuthentication(customerRepo, customerId);
                            if (customerId != null) ViewProfile(customerRepo, bookingRepo, customerId.Value);
                            break;
                        case "11":
                            Console.Write("Are you sure you want to delete your account? (yes/no): ");
                            var confirm = Console.ReadLine()?.Trim().ToLower();
                            customerId = EnsureCustomerAuthentication(customerRepo, customerId);
                            if (customerId == 0)
                            {
                                Console.WriteLine("Authentication failed. Returning to main menu...");
                                break;
                            }
                            if (confirm == "yes")
                            {
                                if (customerId.HasValue && customerRepo.DeleteCustomerAccount(customerId.Value))
                                {
                                    Console.WriteLine("Your account has been deleted.");
                                    customerId = 0;
                                }
                                else
                                {
                                    Console.WriteLine("Account deletion terminated.");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Account deletion canceled.");
                            }
                            break;
                        case "12":
                            customerId = EnsureCustomerAuthentication(customerRepo, customerId);
                            if (customerId != null) MakePayment(bookingRepo, bookingService, customerId.Value);
                            break;
                        case "13": Console.WriteLine("Logging out..."); goto Logout;
                        case "14": Console.WriteLine("Goodbye!"); return;
                        default: Console.WriteLine("Invalid choice. Try again."); break;
                    }
                }
            }
            Logout:
            continue;
        }
    }

    static bool AuthenticateAdmin(CustomerRepository customerRepo)
    {
        const int maxAttempts = 3;
        for (int attempts = 0; attempts < maxAttempts; attempts++)
        {
            Console.Write("Enter Admin Password: ");
            string adminPassword = ReadPassword();
            if (customerRepo.AuthenticateAdmin(adminPassword)) return true;

            int remainingAttempts = maxAttempts - (attempts + 1);
            Console.WriteLine($"Incorrect Password! {remainingAttempts} attempts remaining.");
            if (remainingAttempts == 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Too many failed attempts. Please wait 1 minute before retrying.");
                Console.ResetColor();
                System.Threading.Thread.Sleep(60000);
            }
        }
        return false;
    }

    static int? AuthenticateOrRegisterCustomer(CustomerRepository customerRepo)
    {
        while (true)
        {
            Console.Write("Do you already have an account? (yes/no): ");
            string? hasAccount = Console.ReadLine()?.Trim().ToLower();

            if (hasAccount == "yes") return AuthenticateExistingCustomer(customerRepo);
            if (hasAccount == "no") return RegisterNewCustomer(customerRepo);

            Console.WriteLine("Invalid choice! Please enter 'yes' or 'no'.");
        }
    }

    static int? EnsureCustomerAuthentication(CustomerRepository customerRepo, int? customerId)
    {
        if (customerId != null) return customerId;

        while (true)
        {
            Console.Write("Do you already have an account? (yes/no): ");
            string? hasAccount = Console.ReadLine()?.Trim().ToLower();

            if (hasAccount == "yes")
            {
                return AuthenticateExistingCustomer(customerRepo);
            }
            else if (hasAccount == "no")
            {
                return RegisterNewCustomer(customerRepo);
            }
            else
            {
                Console.WriteLine("Invalid choice! Please enter 'yes' or 'no'.");
            }
        }
    }

    static int? AuthenticateExistingCustomer(CustomerRepository customerRepo)
    {
        Console.Write("Enter Email: ");
        string? email = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(email))
        {
            string? forgotEmail;

            do
            {
                Console.Write("Forgot your email? (yes/no): ");
                forgotEmail = Console.ReadLine()?.Trim().ToLower();

                if (forgotEmail != "yes" && forgotEmail != "no")
                {
                    Console.WriteLine("Invalid input! Please enter 'yes' or 'no'.");
                }
            } while (forgotEmail != "yes" && forgotEmail != "no");

            if (forgotEmail == "yes")
            {
                Console.Write("Enter First Name: ");
                string? firstName;
                do
                {
                    firstName = Console.ReadLine()?.Trim();
                    if (string.IsNullOrEmpty(firstName))
                    {
                        Console.WriteLine("First Name cannot be empty! Please enter your first name.");
                    }
                } while (string.IsNullOrEmpty(firstName));

                Console.Write("Enter Last Name: ");
                string? lastName;
                do
                {
                    lastName = Console.ReadLine()?.Trim();
                    if (string.IsNullOrEmpty(lastName))
                    {
                        Console.WriteLine("Last Name cannot be empty! Please enter your last name.");
                    }
                } while (string.IsNullOrEmpty(lastName));

                var foundCustomer = customerRepo.FindCustomerByName(firstName, lastName);
                if (foundCustomer != null)
                {
                    email = foundCustomer.Email;
                    Console.WriteLine($"Your registered email is: {email}");
                }
                else
                {
                    Console.WriteLine("No account found with that name.");
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        var existingCustomer = customerRepo.GetCustomerByEmail(email);
        if (existingCustomer == null)
        {
            Console.WriteLine("No account found with this email.");
            return null;
        }

        Console.Write("Enter Password: ");
        string? password = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(password))
        {
            Console.Write("Forgot your password? (yes/no): ");
            string? forgotPassword = Console.ReadLine()?.Trim().ToLower();

            if (forgotPassword == "yes")
            {
                string recoveryCode = GenerateRecoveryCode();
                Console.WriteLine("Generating your code...");
                Console.WriteLine($"We've sent a recovery code to your email: {recoveryCode}");

                while (true)
                {
                    Console.Write("Please enter the code: ");
                    string? enteredCode = Console.ReadLine()?.Trim();

                    if (enteredCode == recoveryCode)
                    {
                        Console.WriteLine("Recovery successful! You're now logged in.");
                        return customerRepo.GetCustomerIdByEmail(email);
                    }
                    else
                    {
                        Console.WriteLine("Incorrect recovery code. Try again.");
                    }
                }
            }
            else
            {
                do
                {
                    Console.Write("Enter Password: ");
                    password = Console.ReadLine()?.Trim();

                    if (string.IsNullOrEmpty(password))
                    {
                        Console.WriteLine("Password cannot be empty! Please enter your password.");
                        continue;
                    }

                } while (string.IsNullOrEmpty(password));
            }
        }

        while (true)
        {
            if (!string.IsNullOrEmpty(password) && customerRepo.AuthenticateCustomer(email, password))
            {
                Console.WriteLine("Login Successful!");
                return customerRepo.GetCustomerIdByEmail(email);
            }
            else
            {
                Console.WriteLine("Invalid credentials. Please try again.");
                Console.Write("Enter Password: ");
                password = Console.ReadLine()?.Trim();
            }
        }
    }

    static int RegisterNewCustomer(CustomerRepository customerRepo)
    {
        string firstName, lastName, email, phoneNumber, passwordHash;
        decimal discount;

        do
        {
            Console.Write("Enter First Name: ");
            firstName = Console.ReadLine()!.Trim();
            if (string.IsNullOrEmpty(firstName)) Console.WriteLine("First Name cannot be empty!");
        } while (string.IsNullOrEmpty(firstName));

        do
        {
            Console.Write("Enter Last Name: ");
            lastName = Console.ReadLine()!.Trim();
            if (string.IsNullOrEmpty(lastName)) Console.WriteLine("Last Name cannot be empty!");
        } while (string.IsNullOrEmpty(lastName));

        do
        {
            Console.Write("Enter Email: ");
            email = Console.ReadLine()!.Trim();
            if (string.IsNullOrEmpty(email)) Console.WriteLine("Email cannot be empty!");
        } while (string.IsNullOrEmpty(email));

        while (true)
        {
            Console.Write("Enter Discount (0 if none): ");
            string? discountInput = Console.ReadLine()!.Trim();
            if (string.IsNullOrEmpty(discountInput)) discountInput = "0";

            if (decimal.TryParse(discountInput, out discount) && discount >= 0)
                break;
            Console.WriteLine("Invalid discount! Enter a valid number.");
        }

        do
        {
            Console.Write("Enter Phone Number: ");
            phoneNumber = Console.ReadLine()!.Trim();
            if (string.IsNullOrEmpty(phoneNumber))
            {
                Console.WriteLine("Phone Number cannot be empty!");
            }
            else if (customerRepo.GetCustomerByPhoneNumber(phoneNumber) != null)
            {
                Console.WriteLine("This phone number is already in use. Please enter another number.");
                phoneNumber = "";
            }
        } while (string.IsNullOrEmpty(phoneNumber));

        do
        {
            Console.Write("Enter Password: ");
            passwordHash = Console.ReadLine()!.Trim();
            if (string.IsNullOrEmpty(passwordHash)) Console.WriteLine("Password cannot be empty!");
        } while (string.IsNullOrEmpty(passwordHash));

        if (customerRepo.GetCustomerByEmail(email) != null)
        {
            Console.WriteLine("Email already registered. Please log in instead.");
            return -1;
        }

        Customer newCustomer = new Customer
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Discount = discount,
            PhoneNumber = phoneNumber,
            PasswordHash = passwordHash
        };

        int newCustomerId = customerRepo.RegisterCustomer(newCustomer);
        Console.WriteLine("Registration successful!");
        return newCustomerId;
    }

    static void ViewAllBookings(BookingRepository bookingRepo)
    {
        Console.WriteLine("============================= ALL BOOKINGS ================================");
        Console.WriteLine($"{"Booking ID",-12} {"Customer ID",-12} {"Room ID",-8} {"Check-In",-15} {"Check-Out",-15} {"Paid",-8}");
        Console.WriteLine(new string('-', 75));

        foreach (var booking in bookingRepo.GetAllBookings())
        {
            Console.WriteLine($"{booking.BookingID,-12} {booking.CustomerID,-12} {booking.RoomID,-8} {booking.CheckInDate.ToShortDateString(),-15} {booking.CheckOutDate.ToShortDateString(),-15} {(booking.IsPaid ? "Yes" : "No"),-8}");
        }
    }

    static void ViewRooms(RoomRepository roomRepo)
    {
        Console.WriteLine("============================== ALL ROOMS ==============================");
        Console.WriteLine($"{"Room ID",-8} {"Type",-15} {"Bed Type",-12} {"Price",-10} {"Available",-10} {"Maintenance",-12}");
        Console.WriteLine(new string('-', 71));
        var rooms = roomRepo.GetAllRooms();
        var sortedRooms = rooms.OrderBy(r => r.RoomID);
        foreach (var room in sortedRooms)
        {
            Console.WriteLine($"{room.RoomID,-8} {room.Type,-15} {room.BedType,-12} {room.Price,-10:C} {(room.IsAvailable ? "Yes" : "No"),-10} {(room.IsUnderMaintenance ? "Yes" : "No"),-12}");
        }
    }


    static void ViewAvailableRooms(RoomRepository roomRepo)
    {
        Console.WriteLine("================= AVAILABLE ROOMS =================");
        Console.WriteLine($"{"Room ID",-8} {"Type",-15} {"Bed Type",-12} {"Price",-10}");
        Console.WriteLine(new string('-', 51));
        var rooms = roomRepo.GetAvailableRooms();
        var sortedRooms = rooms.OrderBy(r => r.RoomID);
        foreach (var room in sortedRooms)
        {
            Console.WriteLine($"{room.RoomID,-8} {room.Type,-15} {room.BedType,-12} {room.Price,-10:C}");
        }
    }


    static void BookRoom(IBookingService bookingService, int customerId)
    {
        Console.Write("Enter Room ID: ");
        int roomId;

        while (!int.TryParse(Console.ReadLine(), out roomId) || roomId <= 0)
        {
            Console.WriteLine("Invalid Room ID! Please enter a valid positive number.");
            Console.Write("Enter Room ID: ");
        }

        DateTime checkIn, checkOut;

        while (true)
        {
            Console.Write("Enter Check-in Date (YYYY-MM-DD): ");
            if (DateTime.TryParse(Console.ReadLine(), out checkIn) && checkIn >= DateTime.Today)
            {
                break;
            }
            Console.WriteLine("Invalid Check-in Date! It must be today or a future date.");
        }

        while (true)
        {
            Console.Write("Enter Check-out Date (YYYY-MM-DD): ");
            if (DateTime.TryParse(Console.ReadLine(), out checkOut) && checkOut > checkIn)
            {
                break;
            }
            Console.WriteLine("Invalid Check-out Date! It must be after the Check-in Date.");
        }
        bookingService.BookRoom(customerId, roomId, checkIn, checkOut);
    }

    static void CancelBooking(IBookingService bookingService, int customerId)
    {
        var userBookings = bookingService.GetBookingsByCustomer(customerId);
        if (userBookings.Count() == 0)
        {
            Console.WriteLine("You have no active bookings to cancel.");
            return;
        }

        Console.WriteLine("Your Bookings:");
        foreach (var booking in userBookings)
        {
            Console.WriteLine($"    Booking ID: {booking.BookingID}, Room ID: {booking.RoomID}, Check-in: {booking.CheckInDate}, Check-out: {booking.CheckOutDate}");
        }

        int bookingId;

        while (true)
        {
            Console.Write("Enter Booking ID to cancel: ");
            string? input = Console.ReadLine()?.Trim();

            if (string.IsNullOrEmpty(input))
            {
                Console.WriteLine("Booking ID cannot be empty!");
                continue;
            }

            if (int.TryParse(input, out bookingId))
            {
                break;
            }

            Console.WriteLine("Invalid number! Please enter a valid Booking ID.");
        }

        if (bookingService.CancelBooking(bookingId))
        {
            Console.WriteLine($"Booking {bookingId} has been canceled.");
        }
        else
        {
            Console.WriteLine($"No booking found with ID {bookingId}.");
        }
    }

    static void CheckIn(IBookingService bookingService, BookingRepository bookingRepo, int customerId)
    {
        int bookingId;
        Booking? booking;
        do
        {
            Console.Write("Enter Booking ID for check-in: ");
            while (!int.TryParse(Console.ReadLine(), out bookingId))
            {
                Console.WriteLine("Invalid input. Please enter a valid Booking ID.");
            }
            booking = bookingRepo.GetBookingById(bookingId);
            if (booking == null)
            {
                Console.WriteLine("Booking not found. Please enter a valid Booking ID.");
            }
        } while (booking == null);
        if (bookingService.CheckIn(bookingId, customerId))
        {
            Console.WriteLine("Check-in successful!");
        }
        else
        {
            Console.WriteLine("Failed to check-in.");
        }
    }

    static void CheckOut(IBookingService bookingService, BookingRepository bookingRepo)
    {
        int bookingId;
        Booking? booking;
        do
        {
            Console.Write("Enter Booking ID for check-out: ");
            while (!int.TryParse(Console.ReadLine(), out bookingId))
            {
                Console.WriteLine("Invalid input. Please enter a valid Booking ID.");
            }
            booking = bookingRepo.GetBookingById(bookingId);
            if (booking == null)
            {
                Console.WriteLine("Booking not found. Please enter a valid Booking ID.");
            }
        } while (booking == null);

        if (bookingService.CheckOut(bookingId))
        {
            Console.WriteLine("Check-out successful!");
        }
        else
        {
            Console.WriteLine("Failed to check-out.");
        }
    }

    static void AddRoom(RoomRepository roomRepo)
    {
        RoomType roomType;
        BedType bedType;
        decimal price;
        bool allowsPets;
        string smokingPolicy;

        while (true)
        {
            Console.WriteLine("Choose Room Type:");
            foreach (var type in Enum.GetValues(typeof(RoomType)))
            {
                Console.WriteLine($"- {type}");
            }

            Console.Write("Enter Room Type: ");
            string? roomTypeInput = Console.ReadLine()?.Trim();

            if (!string.IsNullOrEmpty(roomTypeInput) && Enum.TryParse(roomTypeInput, true, out roomType))
            {
                break;
            }
            Console.WriteLine("Invalid Room Type. Try again.");
        }

        while (true)
        {
            Console.WriteLine("Choose Bed Type:");
            foreach (var type in Enum.GetValues(typeof(BedType)))
            {
                Console.WriteLine($"- {type}");
            }

            Console.Write("Enter Bed Type: ");
            string? bedTypeInput = Console.ReadLine()?.Trim();

            if (!string.IsNullOrEmpty(bedTypeInput) && Enum.TryParse(bedTypeInput, true, out bedType))
            {
                break;
            }
            Console.WriteLine("Invalid Bed Type. Try again.");
        }

        while (true)
        {
            Console.Write("Enter Price: ");
            string? priceInput = Console.ReadLine()?.Trim();

            if (!string.IsNullOrEmpty(priceInput) && decimal.TryParse(priceInput, out price) && price > 0)
            {
                break;
            }
            Console.WriteLine("Invalid Price. Enter a valid positive number.");
        }

        while (true)
        {
            Console.Write("Does the room allow pets? (yes/no): ");
            string? petInput = Console.ReadLine()?.Trim().ToLower();

            if (petInput == "yes")
            {
                allowsPets = true;
                break;
            }
            if (petInput == "no")
            {
                allowsPets = false;
                break;
            }
            Console.WriteLine("Invalid input! Enter 'yes' or 'no'.");
        }

        while (true)
        {
            Console.Write("Enter Smoking Policy (Non-smoking / Smoking Allowed): ");
            smokingPolicy = Console.ReadLine()?.Trim() ?? "";

            if (!string.IsNullOrEmpty(smokingPolicy) &&
                (smokingPolicy.Equals("Non-smoking", StringComparison.OrdinalIgnoreCase) ||
                 smokingPolicy.Equals("Smoking Allowed", StringComparison.OrdinalIgnoreCase)))
            {
                break;
            }
            Console.WriteLine("Invalid input! Enter 'Non-smoking' or 'Smoking Allowed'.");
        }

        Room newRoom = new Room
        {
            Type = roomType,
            BedType = bedType,
            Price = price,
            AllowsPets = allowsPets,
            SmokingPolicy = smokingPolicy
        };

        roomRepo.AddRoom(newRoom);
    }

    static void ProcessPayment(IBookingService bookingService)
    {
        int bookingId;

        while (true)
        {
            Console.Write("Enter Booking ID to process payment: ");
            string? input = Console.ReadLine()?.Trim();

            if (!string.IsNullOrEmpty(input) && int.TryParse(input, out bookingId) && bookingId > 0)
            {
                break;
            }
            Console.WriteLine("Invalid Booking ID! Please enter a valid number.");
        }

        if (bookingService.ProcessPaymentForBooking(bookingId))
        {
            Console.WriteLine("Payment processed successfully!");
        }
        else
        {
            Console.WriteLine("Payment failed! Either the booking was not found or it's already paid.");
        }
    }

    static void ViewUnpaidBookings(BookingRepository bookingRepo)
    {
        var unpaidBookings = bookingRepo.ViewUnpaidBookings();

        if (unpaidBookings.Count == 0)
        {
            Console.WriteLine("No unpaid bookings at the moment.");
            return;
        }

        Console.WriteLine("============================== UNPAID BOOKINGS ==============================");
        Console.WriteLine($"{"Booking ID",-12} {"Customer ID",-12} {"Room ID",-8} {"Amount Due",-12}");
        Console.WriteLine(new string('-', 50));

        foreach (var booking in bookingRepo.ViewUnpaidBookings())
        {
            Console.WriteLine($"{booking.BookingID,-12} {booking.CustomerID,-12} {booking.RoomID,-8} {booking.TotalPrice,-12:C}");
        }
    }

    static void ViewCustomerReviews(CustomerRepository customerRepo)
    {
        var reviews = customerRepo.GetAllReviews();

        if (reviews.Count == 0)
        {
            Console.WriteLine("No reviews yet.");
            return;
        }

        Console.WriteLine("============================= CUSTOMER REVIEWS =============================");
        Console.WriteLine($"{"Rating",-8} {"Review",-50} {"Date",-12}");
        Console.WriteLine(new string('-', 76));

        foreach (var (rating, review, createdAt) in reviews)
        {
            string shortReview = (review ?? "(No review)");
            if (shortReview.Length > 45)
            {
                shortReview = shortReview.Substring(0, 42) + "...";
            }

            Console.WriteLine($"{rating,-8} {shortReview,-50} {createdAt:yyyy-MM-dd}");
        }
    }

    static void LeaveReview(CustomerRepository customerRepo, int customerId)
    {
        if (customerId == -1)
        {
            Console.WriteLine("You must be logged in to leave a review!");
            return;
        }

        Console.Write("Enter your rating (1-5): ");
        if (!int.TryParse(Console.ReadLine(), out int rating) || rating < 1 || rating > 5)
        {
            Console.WriteLine("Invalid rating! Must be between 1 and 5.");
            return;
        }

        Console.Write("Leave a review (or press Enter to skip): ");
        string? review = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(review)) review = null;

        customerRepo.AddReview(customerId, rating, review);
        Console.WriteLine("Thank you for your feedback!");
    }

    static string ReadPassword()
    {
        string password = "";
        ConsoleKeyInfo key;

        do
        {
            key = Console.ReadKey(true);

            if (key.Key == ConsoleKey.Backspace && password.Length > 0)
            {
                Console.Write("\b \b");
                password = password[..^1];
            }
            else if (!char.IsControl(key.KeyChar))
            {
                Console.Write("*");
                password += key.KeyChar;
            }
        } while (key.Key != ConsoleKey.Enter);

        Console.WriteLine();
        return password;
    }

    static void ViewProfile(CustomerRepository customerRepo, BookingRepository bookingRepo, int customerId)
    {
        var customer = customerRepo.GetCustomerById(customerId);
        if (customer == null)
        {
            Console.WriteLine("Profile not found.");
            return;
        }

        Console.WriteLine("Your Profile:");
        Console.WriteLine($"    Name: {customer.FirstName} {customer.LastName}");
        Console.WriteLine($"    Email: {customer.Email}");
        Console.WriteLine($"    Phone: {customer.PhoneNumber}");
        Console.WriteLine($"    Discount: {customer.Discount}%");
        Console.WriteLine($"    Password: {customer.PasswordHash}");

        Console.WriteLine("\nYour Bookings:");
        var bookings = bookingRepo.GetBookingsByCustomer(customerId);
        if (bookings.Count() == 0)
        {
            Console.WriteLine("No bookings found.");
        }
        else
        {
            foreach (var booking in bookings)
            {
                Console.WriteLine($"    Booking ID: {booking.BookingID}, Room {booking.RoomID}, " +
                                  $"    Check-in: {booking.CheckInDate:yyyy-MM-dd}, Check-out: {booking.CheckOutDate:yyyy-MM-dd}, " +
                                  $"    Total: ${booking.TotalPrice}");
            }
        }
    }

    static string GenerateRecoveryCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        Random random = new Random();
        return new string(Enumerable.Repeat(chars, 6).Select(s => s[random.Next(s.Length)]).ToArray());
    }

    static void MakePayment(BookingRepository bookingRepo, IBookingService bookingService, int customerId)
    {
        int bookingId;
        decimal totalAmountDue;

        while (true)
        {
            Console.Write("Enter Booking ID: ");
            string? input = Console.ReadLine()?.Trim();

            if (!string.IsNullOrEmpty(input) && int.TryParse(input, out bookingId) && bookingId > 0)
            {
                var booking = bookingRepo.GetBookingById(bookingId);
                if (booking == null || booking.CustomerID != customerId)
                {
                    Console.WriteLine("No booking found with this ID under your account.");
                    continue;
                }
                if (booking.IsPaid)
                {
                    Console.WriteLine("This booking is already paid for!");
                    return;
                }

                totalAmountDue = booking.TotalPrice;
                Console.WriteLine($"Total Amount Due: ${totalAmountDue:F2}");
                break;
            }
            Console.WriteLine("Invalid Booking ID! Please enter a valid number.");
        }

        decimal paymentAmount;

        while (true)
        {
            Console.Write("Enter Payment Amount: ");
            string? input = Console.ReadLine()?.Trim();

            if (!string.IsNullOrEmpty(input) && decimal.TryParse(input, out paymentAmount) && paymentAmount > 0)
            {
                if (paymentAmount < totalAmountDue)
                {
                    Console.WriteLine($"Insufficient payment! You still owe ${totalAmountDue:F2}. Please enter the correct amount.");
                    continue;
                }
                else if (paymentAmount > totalAmountDue)
                {
                    decimal refundAmount = paymentAmount - totalAmountDue;
                    Console.WriteLine($"Payment of ${totalAmountDue:F2} accepted! Refund issued: ${refundAmount:F2}.");
                }
                else
                {
                    Console.WriteLine($"Payment of ${totalAmountDue:F2} successful! Enjoy your stay!");
                }

                bookingService.ProcessPaymentForBooking(bookingId);
                break;
            }
            Console.WriteLine("Invalid Payment Amount! Please enter a valid number.");
        }
    }

    static void ViewFacilities(FacilityRepository facilityRepo)
    {
        var facilities = facilityRepo.GetAllFacilities();

        if (facilities.Count == 0)
        {
            Console.WriteLine("No facilities available.");
            return;
        }

        Console.WriteLine("================ HOTEL FACILITIES ================");
        Console.WriteLine($"{"Facility ID",-12} {"Name",-25} {"Cost %",-8}");
        Console.WriteLine(new string('-', 50));

        foreach (var facility in facilityRepo.GetAllFacilities())
        {
            Console.WriteLine($"{facility.FacilityID,-12} {facility.Name,-25} {facility.CostPercentage,-8:F2}");
        }
    }
}
