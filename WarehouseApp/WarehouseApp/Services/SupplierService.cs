using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using WarehouseApp.Data;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public static class SupplierService
    {
        public static List<Supplier> GetSuppliers(
            string search = "")
        {
            var suppliers = new List<Supplier>();

            DataTable table = Db.Query(
                @"SELECT
                    Id,
                    Name,
                    LegalAddress,
                    Phone,
                    Director
                  FROM dbo.kp_Suppliers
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
                suppliers.Add(new Supplier
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Name = Convert.ToString(
                        row["Name"]) ?? "",

                    LegalAddress = Convert.ToString(
                        row["LegalAddress"]) ?? "",

                    Phone = Convert.ToString(
                        row["Phone"]) ?? "",

                    Director = Convert.ToString(
                        row["Director"]) ?? ""
                });
            }

            return suppliers;
        }

        public static void AddSupplier(Supplier supplier)
        {
            ValidateSupplier(supplier);

            Db.Execute(
                @"INSERT INTO dbo.kp_Suppliers
                  (
                    Name,
                    LegalAddress,
                    Phone,
                    Director
                  )
                  VALUES
                  (
                    @Name,
                    @LegalAddress,
                    @Phone,
                    @Director
                  )",

                GetParameters(supplier));
        }

        public static void UpdateSupplier(
            Supplier supplier)
        {
            ValidateSupplier(supplier);

            var parameters = new List<SqlParameter>(
                GetParameters(supplier));

            parameters.Add(
                new SqlParameter("@Id", supplier.Id));

            int affected = Db.Execute(
                @"UPDATE dbo.kp_Suppliers
                  SET
                    Name = @Name,
                    LegalAddress = @LegalAddress,
                    Phone = @Phone,
                    Director = @Director
                  WHERE Id = @Id",

                parameters.ToArray());

            if (affected == 0)
            {
                throw new InvalidOperationException(
                    "Поставщик не найден.");
            }
        }

        public static void DeleteSupplier(int id)
        {
            int affected = Db.Execute(
                @"DELETE FROM dbo.kp_Suppliers
                  WHERE Id = @Id
                  AND NOT EXISTS
                  (
                    SELECT 1
                    FROM dbo.kp_Invoices
                    WHERE SupplierId = @Id
                  )",

                new SqlParameter("@Id", id));

            if (affected == 0)
            {
                throw new InvalidOperationException(
                    "Поставщик не найден или используется в накладных.");
            }
        }

        private static SqlParameter[] GetParameters(
            Supplier supplier)
        {
            return new SqlParameter[]
            {
                new SqlParameter(
                    "@Name", SqlDbType.NVarChar, 200)
                {
                    Value = supplier.Name.Trim()
                },

                new SqlParameter(
                    "@LegalAddress", SqlDbType.NVarChar, 300)
                {
                    Value = ToDbValue(
                        supplier.LegalAddress)
                },

                new SqlParameter(
                    "@Phone", SqlDbType.NVarChar, 30)
                {
                    Value = ToDbValue(
                        supplier.Phone)
                },

                new SqlParameter(
                    "@Director", SqlDbType.NVarChar, 150)
                {
                    Value = ToDbValue(
                        supplier.Director)
                }
            };
        }

        private static object ToDbValue(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? DBNull.Value
                : value.Trim();
        }

        private static void ValidateSupplier(
            Supplier supplier)
        {
            if (string.IsNullOrWhiteSpace(supplier.Name))
            {
                throw new ArgumentException(
                    "Введите наименование поставщика.");
            }

            if (supplier.Name.Trim().Length > 200)
            {
                throw new ArgumentException(
                    "Наименование слишком длинное.");
            }

            if (supplier.LegalAddress.Trim().Length > 300)
            {
                throw new ArgumentException(
                    "Адрес слишком длинный.");
            }

            if (supplier.Phone.Trim().Length > 30)
            {
                throw new ArgumentException(
                    "Номер телефона слишком длинный.");
            }

            if (supplier.Director.Trim().Length > 150)
            {
                throw new ArgumentException(
                    "ФИО руководителя слишком длинное.");
            }
        }
    }
}