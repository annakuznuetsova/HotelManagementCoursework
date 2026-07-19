using System;
using System.Collections.Generic;
using Npgsql;
using HotelManagementSystem.Models;

namespace HotelManagementSystem.Repositories
{
    public class CustomerRepository
    {
        private readonly string _connectionString;

        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int RegisterCustomer(Customer customer)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO customer (firstname, lastname, email, discount, phonenumber, passwordhash) " +
                    "VALUES (@firstName, @lastName, @email, @discount, @phoneNumber, @passwordHash) RETURNING customerid", conn))
                {
                    cmd.Parameters.AddWithValue("@firstName", customer.FirstName);
                    cmd.Parameters.AddWithValue("@lastName", customer.LastName);
                    cmd.Parameters.AddWithValue("@email", customer.Email);
                    cmd.Parameters.AddWithValue("@discount", customer.Discount);
                    cmd.Parameters.AddWithValue("@phoneNumber", customer.PhoneNumber);
                    cmd.Parameters.AddWithValue("@passwordHash", customer.PasswordHash);

                    object? result = cmd.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : throw new InvalidOperationException("Failed to retrieve Customer ID.");
                }
            }
        }

        public bool DeleteCustomerAccount(int customerId)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();

                using (var bookingCheckCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM booking WHERE customerid = @customerId AND checkoutdate >= CURRENT_DATE", conn))
                {
                    bookingCheckCmd.Parameters.AddWithValue("@customerId", customerId);
                    int activeBookings = Convert.ToInt32(bookingCheckCmd.ExecuteScalar());

                    if (activeBookings > 0)
                    {
                        Console.WriteLine("Cannot delete account because you have active bookings.");
                        return false;
                    }
                }

                using (var deleteReviewsCmd = new NpgsqlCommand(
                    "DELETE FROM reviews WHERE customerid = @customerId", conn))
                {
                    deleteReviewsCmd.Parameters.AddWithValue("@customerId", customerId);
                    deleteReviewsCmd.ExecuteNonQuery();
                }

                using (var deleteCustomerCmd = new NpgsqlCommand(
                    "DELETE FROM customer WHERE customerid = @customerId", conn))
                {
                    deleteCustomerCmd.Parameters.AddWithValue("@customerId", customerId);
                    deleteCustomerCmd.ExecuteNonQuery();
                }
            }

            Console.WriteLine("Account deleted successfully!");
            return true;
        }

        public Customer? GetCustomerById(int customerId)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT * FROM customer WHERE customerid = @customerId", conn))
                {
                    cmd.Parameters.AddWithValue("@customerId", customerId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Customer
                            {
                                CustomerID = reader.GetInt32(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Email = reader.GetString(3),
                                Discount = reader.GetDecimal(4),
                                PhoneNumber = reader.GetString(5),
                                PasswordHash = reader.GetString(6)
                            };
                        }
                    }
                }
            }
            return null;
        }

        public int GetCustomerIdByEmail(string email)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT customerid FROM customer WHERE email = @Email", conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    object? result = cmd.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : -1;  
                }
            }
        }

        public Customer? GetCustomerByEmail(string email)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT * FROM customer WHERE email = @email", conn))
                {
                    cmd.Parameters.AddWithValue("@email", email);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Customer
                            {
                                CustomerID = reader.GetInt32(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Email = reader.GetString(3),
                                Discount = reader.GetDecimal(4),
                                PhoneNumber = reader.GetString(5),
                                PasswordHash = reader.GetString(6)
                            };
                        }
                    }
                }
            }
            return null;  
        }

        public List<Customer> GetAllCustomers()
        {
            var customers = new List<Customer>();
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT * FROM customer", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        customers.Add(new Customer
                        {
                            CustomerID = reader.GetInt32(0),
                            FirstName = reader.GetString(1),
                            LastName = reader.GetString(2),
                            Email = reader.GetString(3),
                            Discount = reader.GetDecimal(4),
                            PhoneNumber = reader.GetString(5),
                            PasswordHash = reader.GetString(6)
                        });
                    }
                }
            }
            return customers;
        }

        public bool AuthenticateCustomer(string email, string password)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM customer WHERE email = @Email AND passwordhash = @Password", conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    cmd.Parameters.AddWithValue("@Password", password);
                    return (long)cmd.ExecuteScalar()! > 0;
                }
            }
        }

        private const string AdminPassword = "Admin123"; 

        public bool AuthenticateAdmin(string password)
        {
            return password == AdminPassword;
        }

        public void AddReview(int customerId, int rating, string? review)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO reviews (customerid, rating, review) VALUES (@customerId, @rating, @review)", conn))
                {
                    cmd.Parameters.AddWithValue("@customerId", customerId);
                    cmd.Parameters.AddWithValue("@rating", rating);
                    cmd.Parameters.AddWithValue("@review", (object?)review ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            Console.WriteLine("Review submitted successfully!");
        }

        public List<(int Rating, string? Review, DateTime CreatedAt)> GetAllReviews()
        {
            var reviews = new List<(int, string?, DateTime)>();

            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT rating, review, created_at FROM reviews", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        reviews.Add((reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetString(1), reader.GetDateTime(2)));
                    }
                }
            }
            return reviews;
        }

        public Customer? FindCustomerByName(string firstName, string lastName)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT * FROM customer WHERE firstname = @firstName AND lastname = @lastName", conn))
                {
                    cmd.Parameters.AddWithValue("@firstName", firstName);
                    cmd.Parameters.AddWithValue("@lastName", lastName);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Customer
                            {
                                CustomerID = reader.GetInt32(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Email = reader.GetString(3),
                                Discount = reader.GetDecimal(4),
                                PhoneNumber = reader.GetString(5),
                                PasswordHash = reader.GetString(6)
                            };
                        }
                    }
                }
            }
            return null;
        }

        public Customer? GetCustomerByPhoneNumber(string phoneNumber)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT customerid, firstname, lastname, email, phonenumber, discount, passwordhash FROM customer WHERE phonenumber = @phoneNumber", conn))
                {
                    cmd.Parameters.AddWithValue("@phoneNumber", phoneNumber);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Customer
                            {
                                CustomerID = reader.GetInt32(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Email = reader.GetString(3),
                                PhoneNumber = reader.GetString(4),
                                Discount = reader.GetDecimal(5),
                                PasswordHash = reader.GetString(6)
                            };
                        }
                    }
                }
            }
            return null; 
        }
    }
}
