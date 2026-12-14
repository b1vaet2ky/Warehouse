using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using WarehouseApp.Data;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public static class CustomerService
    {
        public static List<Customer> GetCustomers(
            string search = "")
        {
            var customers = new List<Customer>();

            DataTable table = Db.Query(
                @"SELECT
                    Id,
                    Name,
                    Address,
                    Phone,
                    Director,
                    Discount
                  FROM dbo.kp_Customers
                  WHERE
                    @Search = N''
                    OR Name LIKE N'%' + @Search + N'%'
                    OR Phone LIKE N'%' + @Search + N'%'
                    OR Director LIKE N'%' + @Search + N'%'
                  ORDER BY Name",

                new SqlParameter(
                    "@Search", search.Trim()));

            foreach (DataRow row in table.Rows)
            {
                customers.Add(new Customer
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Name = Convert.ToString(
                        row["Name"]) ?? "",

                    Address = Convert.ToString(
                        row["Address"]) ?? "",

                    Phone = Convert.ToString(
                        row["Phone"]) ?? "",

                    Director = Convert.ToString(
                        row["Director"]) ?? "",

                    Discount = Convert.ToDecimal(
                        row["Discount"])
                });
            }

            return customers;
        }

        public static void AddCustomer(Customer customer)
        {
            ValidateCustomer(customer);

            Db.Execute(
                @"INSERT INTO dbo.kp_Customers
                  (
                    Name,
                    Address,
                    Phone,
                    Director,
                    Discount
                  )
                  VALUES
                  (
                    @Name,
                    @Address,
                    @Phone,
                    @Director,
                    @Discount
                  )",

                GetParameters(customer));
        }

        public static void UpdateCustomer(
            Customer customer)
        {
            ValidateCustomer(customer);

            var parameters = new List<SqlParameter>(
                GetParameters(customer));

            parameters.Add(
                new SqlParameter("@Id", customer.Id));

            int affected = Db.Execute(
                @"UPDATE dbo.kp_Customers
                  SET
                    Name = @Name,
                    Address = @Address,
                    Phone = @Phone,
                    Director = @Director,
                    Discount = @Discount
                  WHERE Id = @Id",

                parameters.ToArray());

            if (affected == 0)
            {
                throw new InvalidOperationException(
                    "Клиент не найден.");
            }
        }

        public static void DeleteCustomer(int id)
        {
            int affected = Db.Execute(
                @"DELETE FROM dbo.kp_Customers
                  WHERE Id = @Id
                  AND NOT EXISTS
                  (
                    SELECT 1
                    FROM dbo.kp_Invoices
                    WHERE CustomerId = @Id
                  )",

                new SqlParameter("@Id", id));

            if (affected == 0)
            {
                throw new InvalidOperationException(
                    "Клиент не найден или используется в накладных.");
            }
        }

        private static SqlParameter[] GetParameters(
            Customer customer)
        {
            return new SqlParameter[]
            {
                new SqlParameter(
                    "@Name", SqlDbType.NVarChar, 200)
                {
                    Value = customer.Name.Trim()
                },

                new SqlParameter(
                    "@Address", SqlDbType.NVarChar, 300)
                {
                    Value = ToDbValue(
                        customer.Address)
                },

                new SqlParameter(
                    "@Phone", SqlDbType.NVarChar, 30)
                {
                    Value = ToDbValue(
                        customer.Phone)
                },

                new SqlParameter(
                    "@Director", SqlDbType.NVarChar, 150)
                {
                    Value = ToDbValue(
                        customer.Director)
                },

                new SqlParameter(
                    "@Discount", SqlDbType.Decimal)
                {
                    Precision = 5,
                    Scale = 2,
                    Value = customer.Discount
                }
            };
        }

        private static object ToDbValue(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? DBNull.Value
                : value.Trim();
        }

        private static void ValidateCustomer(
            Customer customer)
        {
            if (string.IsNullOrWhiteSpace(customer.Name))
            {
                throw new ArgumentException(
                    "Введите наименование клиента.");
            }

            if (customer.Name.Trim().Length > 200)
            {
                throw new ArgumentException(
                    "Наименование слишком длинное.");
            }

            if (customer.Address.Trim().Length > 300)
            {
                throw new ArgumentException(
                    "Адрес слишком длинный.");
            }

            if (customer.Phone.Trim().Length > 30)
            {
                throw new ArgumentException(
                    "Номер телефона слишком длинный.");
            }

            if (customer.Director.Trim().Length > 150)
            {
                throw new ArgumentException(
                    "ФИО руководителя слишком длинное.");
            }

            if (customer.Discount < 0 ||
                customer.Discount > 100)
            {
                throw new ArgumentException(
                    "Скидка должна быть от 0 до 100 процентов.");
            }

            if (decimal.Round(customer.Discount, 2)
                != customer.Discount)
            {
                throw new ArgumentException(
                    "Скидка должна содержать не более двух знаков после запятой.");
            }
        }
    }
}