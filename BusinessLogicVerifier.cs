using WeAreCars.Data;
using WeAreCars.Models;
using System.Text.Json;

namespace WeAreCars
{
    /// <summary>
    /// Automated self-test. Run with <c>dotnet run -- --verify</c>. It checks login/lockout, the pricing formula,
    /// every validation rule, vehicle availability, double-booking protection, data persistence and that every
    /// screen can be created - and throws an exception as soon as anything is wrong.
    /// </summary>
    public static class BusinessLogicVerifier
    {
        /// <summary>Executes every check, printing the results to the console.</summary>
        public static void RunVerification()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("WeAreCars - Business Logic & Verification");
            Console.WriteLine("========================================");

            // Test 1: Authentication & Lockout
            Console.WriteLine("\n[1] Testing Authentication & Lockout...");
            var staff = new Staff();
            string err;

            // Successful login
            bool ok = staff.ValidateLogin("sta001", "givemethekeys123", out err);
            Console.WriteLine($"Correct credentials -> Success: {ok}, Err: '{err}'");
            if (!ok) throw new Exception("Login with valid credentials failed!");

            // Case-insensitivity for username
            ok = staff.ValidateLogin("STA001", "givemethekeys123", out err);
            Console.WriteLine($"Case-insensitive username -> Success: {ok}");
            if (!ok) throw new Exception("Case-insensitive username failed!");

            // 3 Failed attempts lockout
            staff.Logout();
            staff.ValidateLogin("sta001", "wrongpass1", out err);
            Console.WriteLine($"Attempt 1 fail -> Remaining attempts message: '{err}'");
            staff.ValidateLogin("sta001", "wrongpass2", out err);
            Console.WriteLine($"Attempt 2 fail -> Remaining attempts message: '{err}'");
            staff.ValidateLogin("sta001", "wrongpass3", out err);
            Console.WriteLine($"Attempt 3 fail -> Lockout message: '{err}'");
            Console.WriteLine($"IsLocked: {staff.IsLocked}");

            if (!staff.IsLocked || !err.Contains("Account Locked. Contact Administrator."))
            {
                throw new Exception("Account lockout failed!");
            }

            // Attempting login while locked
            staff.ValidateLogin("sta001", "givemethekeys123", out err);
            Console.WriteLine($"Login while locked -> Blocked with: '{err}'");
            if (!err.Contains("Account Locked")) throw new Exception("Locked account permitted login!");

            // Test 2: Pricing Formula Verification
            Console.WriteLine("\n[2] Testing Pricing Calculation Formula...");
            // Formula: Total Cost = (Days * 25) + Car Surcharge + Fuel Surcharge + (Extras * Days)

            // Test Case 1: City (£0), Petrol (£0), No extras, 2 days -> £50
            var b1 = new Booking { Days = 2, CarType = CarType.City, FuelType = FuelType.Petrol };
            decimal cost1 = b1.CalculateCost();
            Console.WriteLine($"Test Case 1 (2 days, City, Petrol): Expected £50, Actual: £{cost1}");
            if (cost1 != 50m) throw new Exception($"Cost mismatch: {cost1} != 50");

            // Test Case 2: Family (+£50), Petrol (£0), No extras, 3 days -> (3*25) + 50 = £125
            var b2 = new Booking { Days = 3, CarType = CarType.Family, FuelType = FuelType.Petrol };
            decimal cost2 = b2.CalculateCost();
            Console.WriteLine($"Test Case 2 (3 days, Family, Petrol): Expected £125, Actual: £{cost2}");
            if (cost2 != 125m) throw new Exception($"Cost mismatch: {cost2} != 125");

            // Test Case 3: Sports (+£75), Full Electric (+£50), Unlimited Mileage (£10/day), 5 days -> (5*25) + 75 + 50 + (10*5) = 125 + 125 + 50 = £300
            var b3 = new Booking
            {
                Days = 5,
                CarType = CarType.Sports,
                FuelType = FuelType.FullElectric,
                HasUnlimitedMileage = true
            };
            decimal cost3 = b3.CalculateCost();
            Console.WriteLine($"Test Case 3 (5 days, Sports, Electric, Mileage): Expected £300, Actual: £{cost3}");
            if (cost3 != 300m) throw new Exception($"Cost mismatch: {cost3} != 300");

            // Test Case 4: SUV (+£65), Hybrid (+£30), Breakdown Cover (£2/day) + Unlimited Mileage (£10/day), 4 days -> (4*25) + 65 + 30 + (12*4) = 100 + 95 + 48 = £243
            var b4 = new Booking
            {
                Days = 4,
                CarType = CarType.SUV,
                FuelType = FuelType.Hybrid,
                HasUnlimitedMileage = true,
                HasBreakdownCover = true
            };
            decimal cost4 = b4.CalculateCost();
            Console.WriteLine($"Test Case 4 (4 days, SUV, Hybrid, Both Extras): Expected £243, Actual: £{cost4}");
            if (cost4 != 243m) throw new Exception($"Cost mismatch: {cost4} != 243");

            // Test Case 5: the worked example from the documentation: 5-day Family, Hybrid, Breakdown Cover -> (25x5)+50+30+(2x5) = £215
            var b5 = new Booking { Days = 5, CarType = CarType.Family, FuelType = FuelType.Hybrid, HasBreakdownCover = true };
            decimal cost5 = b5.CalculateCost();
            Console.WriteLine($"Test Case 5 (documentation example): Expected £215, Actual: £{cost5}");
            if (cost5 != 215m) throw new Exception($"Cost mismatch: {cost5} != 215");

            // Test Case 6: boundaries - 1 day and 28 days, cheapest and dearest options
            Check(new Booking { Days = 1, CarType = CarType.City, FuelType = FuelType.Petrol }.CalculateCost() == 25m, "1-day minimum price wrong");
            Check(new Booking { Days = 28, CarType = CarType.Sports, FuelType = FuelType.FullElectric, HasUnlimitedMileage = true, HasBreakdownCover = true }.CalculateCost() == 28 * 25 + 75 + 50 + 28 * 12,
                "28-day maximum price wrong");

            // Test 3: Validation Constraints (License & Duration)
            Console.WriteLine("\n[3] Testing Validation Constraints...");
            var invalidBooking1 = new Booking
            {
                CustomerFirstName = "John",
                CustomerSurname = "Doe",
                CustomerAddress = "123 Street",
                CustomerAge = 25,
                HasValidLicense = false, // Invalid license
                CustomerPhone = "5551234567",
                CustomerEmail = "john@example.com",
                Days = 5
            };
            bool v1 = invalidBooking1.Validate(out string vErr1);
            Console.WriteLine($"Invalid license check -> Valid: {v1}, Error: '{vErr1}'");
            if (v1 || !vErr1.Contains("valid driving license")) throw new Exception("License check failed!");

            var invalidBooking2 = new Booking
            {
                CustomerFirstName = "John",
                CustomerSurname = "Doe",
                CustomerAddress = "123 Street",
                CustomerAge = 25,
                HasValidLicense = true,
                CustomerPhone = "5551234567",
                CustomerEmail = "john@example.com",
                Days = 29 // Exceeds 28 days constraint
            };
            bool v2 = invalidBooking2.Validate(out string vErr2);
            Console.WriteLine($"Duration > 28 days check -> Valid: {v2}, Error: '{vErr2}'");
            if (v2 || !vErr2.Contains("between 1 and 28 days")) throw new Exception("Duration check failed!");

            var invalidBooking3 = new Booking
            {
                CustomerFirstName = "John",
                CustomerSurname = "Doe",
                CustomerAddress = "123 Street",
                CustomerAge = 16, // Under 17
                HasValidLicense = true,
                CustomerPhone = "5551234567",
                CustomerEmail = "john@example.com",
                Days = 5
            };
            bool v3 = invalidBooking3.Validate(out string vErr3);
            Console.WriteLine($"Age < 17 check -> Valid: {v3}, Error: '{vErr3}'");
            if (v3 || !vErr3.Contains("at least 17 years old")) throw new Exception("Age check failed!");

            // Test 3b: every individual validation rule (names, address, phone, email, age)
            Console.WriteLine("\n[3b] Testing Detailed Input Validation...");
            Check(InputValidator.ValidateName("", "First Name") != null, "Empty name must be rejected");
            Check(InputValidator.ValidateName("J0hn", "First Name") != null, "Digits in a name must be rejected");
            Check(InputValidator.ValidateName("Mary-Jane", "First Name") == null, "Hyphenated name must be accepted");
            Check(InputValidator.ValidateName("O'Neil", "Surname") == null, "Apostrophe in a name must be accepted");
            Check(InputValidator.ValidateAddress("12") != null, "Too-short address must be rejected");
            Check(InputValidator.ValidateAddress("12 High Street, Sunderland") == null, "Normal address must be accepted");
            Check(InputValidator.ValidatePhone("") == null, "Phone is optional");
            Check(InputValidator.ValidatePhone("abc") != null, "Letters in a phone number must be rejected");
            Check(InputValidator.ValidatePhone("07700 900123") == null, "Normal phone must be accepted");
            Check(InputValidator.ValidateEmail("") == null, "Email is optional");
            Check(InputValidator.ValidateEmail("not-an-email") != null, "Bad email must be rejected");
            Check(InputValidator.ValidateEmail("a.b@example.com") == null, "Good email must be accepted");
            Check(InputValidator.ValidateAge(17) == null && InputValidator.ValidateAge(16) != null, "Age boundary 17 failed");
            Check(new Booking { CustomerAge = 17, HasValidLicense = true }.IsEligible(), "A 17-year-old with a valid licence must be eligible");
            Check(InputValidator.ValidateDays(1) == null && InputValidator.ValidateDays(28) == null, "Day boundaries 1 and 28 must be accepted");
            Check(InputValidator.ValidateDays(0) != null && InputValidator.ValidateDays(29) != null, "Days 0 and 29 must be rejected");
            Console.WriteLine("All detailed validation rules behave correctly.");

            // Test 3c: several errors are reported together
            var multi = new Booking { CustomerAge = 10, HasValidLicense = false, Days = 40 };
            Check(multi.GetValidationErrors().Count >= 6, "Booking with many problems should report them all");
            Console.WriteLine($"Booking with many problems reports {multi.GetValidationErrors().Count} errors at once.");

            // Test 3d: eligibility (class diagram method isEligible)
            Check(new Booking { CustomerAge = 30, HasValidLicense = true }.IsEligible(), "Adult with licence must be eligible");
            Check(!new Booking { CustomerAge = 30, HasValidLicense = false }.IsEligible(), "No licence must be ineligible");
            Check(!new Booking { CustomerAge = 16, HasValidLicense = true }.IsEligible(), "Under 17 must be ineligible");

            // Test 3e: vehicle availability, exact matching and double-booking protection
            Console.WriteLine("\n[3e] Testing Vehicle Availability & Booking Rules...");
            var sys = new Data.RentalSystem(null); // in-memory copy: does not touch the real save file

            foreach (CarType ct in Enum.GetValues<CarType>())
            {
                foreach (FuelType ft in Enum.GetValues<FuelType>())
                {
                    var found = sys.FindAvailableCar(ct, ft);
                    Check(found != null && found.Type == ct && found.Fuel == ft,
                        $"No exactly-matching available car for {ct} + {ft}");
                    Check(sys.CountAvailable(ct, ft) >= 2,
                        $"Fewer than two free cars for {ct} + {ft}");
                }
            }
            Check(sys.Customers.All(c =>
                InputValidator.ValidateName(c.FirstName, "First name") == null &&
                InputValidator.ValidateName(c.Surname, "Surname") == null &&
                InputValidator.ValidateEmail(c.Email) == null &&
                InputValidator.ValidatePhone(c.Phone) == null),
                "Sample customers must have realistic names and valid contact details");
            Check(sys.Bookings.All(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Completed),
                "Sample bookings may only be confirmed or completed");
            Check(sys.TotalBookingsCount == 5 && sys.CompletedBookingsCount == 0 &&
                sys.RentedVehiclesCount == 5 && sys.AvailableVehiclesCount == 32 &&
                sys.TotalFleetCount == 37 && sys.FleetUtilizationPercentage == 500m / 37m &&
                sys.TotalRevenue == 0m &&
                sys.Bookings.All(b => b.TotalCost == b.CalculatedTotalCost),
                "Initial booking, completed rental, active rental, or revenue statistics are incorrect");
            // Sample bookings: B001 125 + B002 125 + B003 100 + B004 243 + B005 50 = 643 (all active, none cancelled).
            Check(sys.TotalBookedValue == 643m,
                "Total booked value must include every active (confirmed) booking: expected 643");
            Console.WriteLine("Every type + fuel combination has two free cars; sample customers and statuses are valid.");

            var electricSports = sys.FindAvailableCar(CarType.Sports, FuelType.FullElectric)!;
            var good = new Booking
            {
                CustomerFirstName = "Test", CustomerSurname = "Customer", CustomerAddress = "1 Test Street, Sunderland",
                CustomerAge = 17, HasValidLicense = true, Days = 5, CarType = CarType.Sports, FuelType = FuelType.FullElectric,
                VehicleID = electricSports.VehicleID, VehicleModel = electricSports.FullTitle
            };
            int bookingsBefore = sys.Bookings.Count;
            sys.AddBooking(good);
            Check(sys.Bookings.Count == bookingsBefore + 1, "Booking was not stored");
            Check(electricSports.IsRented, "Car was not marked as rented");
            Check(sys.TotalRevenue == 0m && sys.RentedVehiclesCount == 6 &&
                good.TotalCost == 5 * Booking.BaseRatePerDay + Car.GetCarTypeSurcharge(CarType.Sports) +
                Car.GetFuelTypeSurcharge(FuelType.FullElectric),
                "Booking totals, revenue, or rented-vehicle count were not updated");
            // The new booking is worth (5 x 25) + 75 + 50 = 250, so the total booked value rises from 643 to 893.
            Check(sys.TotalBookedValue == 893m, "Total booked value must include the new active booking");
            var testCustomer = sys.Customers.Single(c => c.FullName == "Test Customer");
            Check(sys.GetActiveBookingsForCustomer(testCustomer.CustomerID).Single().BookingID == good.BookingID,
                "The customer record must expose its active rental");
            // The fleet has two Sports + FullElectric cars, so the NEXT free one must be a different car.
            Check(sys.FindAvailableCar(CarType.Sports, FuelType.FullElectric)?.VehicleID != electricSports.VehicleID, "Rented car must no longer be available");
            Check(sys.Customers.Any(c => c.FirstName == "Test" && c.Surname == "Customer"), "New customer was not created");
            Console.WriteLine($"Booking {good.BookingID} stored, car {electricSports.VehicleID} reserved, customer created.");

            // Name normalization reuses the existing customer record for a returning customer.
            int customerCountBeforeReturnBooking = sys.Customers.Count;
            var returningCustomerCar = sys.FindAvailableCar(CarType.City, FuelType.Diesel)!;
            sys.AddBooking(new Booking
            {
                CustomerFirstName = "daniel",
                CustomerSurname = "thompson",
                CustomerAddress = "12 Fawcett Street, Sunderland SR1 1RH",
                CustomerAge = 28,
                HasValidLicense = true,
                Days = 2,
                CarType = CarType.City,
                FuelType = FuelType.Diesel,
                VehicleID = returningCustomerCar.VehicleID,
                VehicleModel = returningCustomerCar.FullTitle
            });
            Check(sys.Customers.Count == customerCountBeforeReturnBooking &&
                sys.Customers.Single(c => c.CustomerID == "C001").TotalBookingsCount == 3,
                "A returning customer must update the existing record rather than create a duplicate");

            // A second booking for the same (now rented) car must be refused.
            bool doubleBookingBlocked = false;
            try { sys.AddBooking(new Booking { CustomerFirstName = "Other", CustomerSurname = "Person", CustomerAddress = "2 Test Street, Sunderland", CustomerAge = 40, HasValidLicense = true, Days = 2, VehicleID = electricSports.VehicleID }); }
            catch (InvalidOperationException) { doubleBookingBlocked = true; }
            Check(doubleBookingBlocked, "Double booking of the same car was not blocked");
            Console.WriteLine("Double-booking of an already rented car is blocked.");

            // Two bookings in a row must be two separate records (regression test for the draft-booking bug).
            var second = new Booking
            {
                CustomerFirstName = "Second", CustomerSurname = "Person", CustomerAddress = "3 Test Street, Sunderland",
                CustomerAge = 22, HasValidLicense = true, Days = 1, CarType = CarType.City, FuelType = FuelType.Diesel,
                VehicleID = sys.FindAvailableCar(CarType.City, FuelType.Diesel)!.VehicleID
            };
            sys.AddBooking(second);
            Check(!ReferenceEquals(good, second) && sys.Bookings.Select(b => b.BookingID).Distinct().Count() == sys.Bookings.Count,
                "Bookings must be separate records with unique IDs");
            Console.WriteLine($"Second booking {second.BookingID} is a separate record from {good.BookingID}.");

            decimal revenueBeforeCompletion = sys.TotalRevenue;
            second.Status = BookingStatus.Cancelled;
            Check(sys.TotalRevenue == revenueBeforeCompletion && sys.CompletedBookingsCount == 0,
                "Cancelled bookings must not contribute to revenue or completed booking counts");
            second.Status = BookingStatus.Completed;
            Check(sys.TotalRevenue == revenueBeforeCompletion + second.CalculatedTotalCost &&
                sys.CompletedBookingsCount == 1,
                "Completed booking revenue and completed booking count must include completed rentals only");
            second.Status = BookingStatus.Confirmed;

            bool underageBookingRejected = false;
            try
            {
                sys.AddBooking(new Booking
                {
                    CustomerFirstName = "Young", CustomerSurname = "Customer",
                    CustomerAddress = "5 Test Street, Sunderland", CustomerAge = 16,
                    HasValidLicense = true, Days = 1,
                    VehicleID = sys.FindAvailableCar(CarType.City, FuelType.Petrol)!.VehicleID
                });
            }
            catch (ArgumentException) { underageBookingRejected = true; }
            Check(underageBookingRejected, "A customer younger than 17 was accepted during booking");

            // Invalid data must never be stored.
            bool invalidRejected = false;
            try { sys.AddBooking(new Booking { CustomerFirstName = "X", HasValidLicense = false }); }
            catch (ArgumentException) { invalidRejected = true; }
            Check(invalidRejected, "Invalid booking was accepted");

            // Returning the car frees it and completes the booking.
            sys.ReturnBooking(good.BookingID);
            Check(!electricSports.IsRented && good.Status == BookingStatus.Completed &&
                sys.CompletedBookingsCount == 1 && sys.RentedVehiclesCount == 7 &&
                sys.AvailableVehiclesCount == 30 && sys.TotalFleetCount == 37 &&
                sys.TotalRevenue == good.CalculatedTotalCost &&
                sys.GetActiveBookingsForCustomer(testCustomer.CustomerID).Count == 0,
                "Return did not update the booking, revenue, or rental statistics correctly");
            Console.WriteLine("Returning a car makes it available again and completes its booking.");

            bool duplicateReturnRejected = false;
            try { sys.ReturnVehicle(electricSports.VehicleID); }
            catch (InvalidOperationException) { duplicateReturnRejected = true; }
            Check(duplicateReturnRejected, "A completed booking must not be returned a second time");

            // A cancelled booking is not counted in the total booked value.
            decimal bookedWithSecond = sys.TotalBookedValue;
            second.Status = BookingStatus.Cancelled;
            Check(sys.TotalBookedValue == bookedWithSecond - second.CalculatedTotalCost,
                "Cancelled bookings must not count towards the total booked value");
            second.Status = BookingStatus.Confirmed;

            // Test 3f: data is saved to disk and reloaded
            Console.WriteLine("\n[3f] Testing Data Persistence (JSON)...");
            string tempFile = Path.Combine(Path.GetTempPath(), $"wearecars_test_{Guid.NewGuid():N}.json");
            try
            {
                var writer = new Data.RentalSystem(tempFile);
                var car = writer.FindAvailableCar(CarType.City, FuelType.Hybrid)!;
                writer.AddBooking(new Booking
                {
                    CustomerFirstName = "Saved", CustomerSurname = "Customer", CustomerAddress = "4 Test Street, Sunderland",
                    CustomerAge = 33, HasValidLicense = true, Days = 7, CarType = CarType.City, FuelType = FuelType.Hybrid,
                    HasBreakdownCover = true, VehicleID = car.VehicleID, VehicleModel = car.FullTitle
                });

                var reader = new Data.RentalSystem(tempFile); // simulates restarting the program
                var reloaded = reader.Bookings.FirstOrDefault(b => b.CustomerSurname == "Customer" && b.CustomerFirstName == "Saved");
                Check(reloaded != null, "Saved booking was not reloaded from disk");
                using (var savedJson = JsonDocument.Parse(File.ReadAllText(tempFile)))
                {
                    Check(savedJson.RootElement.GetProperty("DataVersion").GetInt32() == 1,
                        "The JSON save must include the current data version");
                }
                // (7 x 25) + 0 + 30 + (2 x 7) = 175 + 30 + 14 = 219
                Check(reloaded!.TotalCost == 219m && reloaded.HasBreakdownCover && reloaded.CarType == CarType.City,
                    "Reloaded booking data does not match what was saved");
                Check(reader.Vehicles.First(v => v.VehicleID == car.VehicleID).IsRented, "Reloaded car should still be rented");
                Console.WriteLine($"Booking reloaded from disk with total £{reloaded.TotalCost} - persistence works.");

                // Legacy and older snapshots must be replaced with the current clean sample data.
                File.WriteAllText(tempFile, "{\"Vehicles\":[{}]}");
                var migrated = new Data.RentalSystem(tempFile);
                Check(migrated.Vehicles.Count > 1 && migrated.Bookings.Any(b => b.BookingID == "B001"),
                    "A save file without a version must be rebuilt from clean sample data");
                File.WriteAllText(tempFile, "{\"DataVersion\":0,\"Vehicles\":[{}]}");
                migrated = new Data.RentalSystem(tempFile);
                Check(migrated.Vehicles.Count > 1 && migrated.Bookings.Any(b => b.BookingID == "B001"),
                    "An older save file must be rebuilt from clean sample data");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }

            Console.WriteLine("\n[4] Testing Forms & Views Initialization...");
            // Verify Asset Loading
            var hero = Theme.AssetManager.GetHeroImage();
            Console.WriteLine($"Hero image loaded: {hero != null} ({hero?.Width}x{hero?.Height})");
            var carCity = Theme.AssetManager.GetCarImage("City");
            Console.WriteLine($"City car image loaded: {carCity != null}");

            // Verify Forms Instantiation
            using var splash = new Forms.SplashScreenForm();
            Console.WriteLine("SplashScreenForm initialized successfully.");

            using var login = new Forms.LoginForm();
            Console.WriteLine("LoginForm initialized successfully.");

            using var main = new Forms.MainContainerForm();
            Console.WriteLine("MainContainerForm initialized successfully.");

            // Switch to each view in MainContainerForm
            string[] views = { "Dashboard", "New Booking", "Bookings", "Rented Vehicles", "Customers", "Vehicles", "Reports", "Help" };
            foreach (var v in views)
            {
                main.NavigateTo(v);
                Console.WriteLine($"MainContainerForm navigated to view '{v}' successfully.");
            }

            using var details = new Forms.BookingDetailsDialog(RentalSystem.Instance.Bookings[0]);
            Console.WriteLine("BookingDetailsDialog initialized successfully.");

            using var addVeh = new Forms.AddVehicleDialog();
            Console.WriteLine("AddVehicleDialog initialized successfully.");

            using var about = new Forms.AboutDialog();
            Console.WriteLine("AboutDialog initialized successfully.");

            // Exercise the content screens at representative window sizes so fixed-size
            // headers, fields, and tables remain laid out when the available area changes.
            main.WindowState = FormWindowState.Normal;
            var layoutSizes = new[]
            {
                new Size(1000, 620),
                new Size(1280, 720),
                new Size(1600, 900)
            };
            string[] layoutViews = { "Dashboard", "New Booking", "Bookings", "Rented Vehicles", "Customers", "Vehicles", "Reports", "Help" };
            Console.WriteLine("\n[5] Responsive Screen Layout Verification...");
            foreach (var size in layoutSizes)
            {
                main.ClientSize = size;
                foreach (var viewName in layoutViews)
                {
                    main.NavigateTo(viewName);
                    main.PerformLayout();
                    var diagnostics = main.GetLayoutDiagnostics();
                    int viewStart = diagnostics.IndexOf("Current View (", StringComparison.Ordinal);
                    int widthStart = viewStart < 0
                        ? -1
                        : diagnostics.IndexOf("Width=", viewStart, StringComparison.Ordinal);
                    int heightStart = viewStart < 0
                        ? -1
                        : diagnostics.IndexOf("Height=", viewStart, StringComparison.Ordinal);
                    int viewLineEnd = viewStart < 0
                        ? -1
                        : diagnostics.IndexOf(Environment.NewLine, viewStart, StringComparison.Ordinal);
                    bool hasVisibleBounds =
                        widthStart >= 0 &&
                        heightStart > widthStart &&
                        viewLineEnd > heightStart &&
                        int.TryParse(diagnostics.Substring(widthStart + 6, heightStart - widthStart - 7), out int width) &&
                        int.TryParse(diagnostics.Substring(heightStart + 7, viewLineEnd - heightStart - 8), out int height) &&
                        width > 0 &&
                        height > 0;
                    if (!hasVisibleBounds)
                    {
                        throw new Exception($"Layout diagnostics missing for '{viewName}' at {size}.");
                    }

                    Console.WriteLine($"{viewName} laid out at {size}.");
                }
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("ALL BUSINESS LOGIC & UI TESTS PASSED!");
            Console.WriteLine("========================================");
        }

        /// <summary>Throws (failing the test run) when a condition is false.</summary>
        private static void Check(bool condition, string failureMessage)
        {
            if (!condition)
            {
                throw new Exception("TEST FAILED: " + failureMessage);
            }
        }
    }
}
