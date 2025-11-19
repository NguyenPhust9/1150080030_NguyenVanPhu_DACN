using Cosmetics.Interfaces;
using Cosmetics.Models;
using Cosmetics.Repository;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Cosmetics.Services
{
    public class ProductService : IProductService
    {
        private readonly DataContext _context;

        public ProductService(DataContext context)
        {
            _context = context;
        }

        public void ImportExcel(string filePath, int categoryId)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("File không tồn tại.", filePath);

            using var package = new ExcelPackage(new FileInfo(filePath));
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null || worksheet.Dimension == null)
                throw new Exception("Excel không có worksheet hợp lệ hoặc rỗng.");

            int rowCount = worksheet.Dimension.Rows;
            int colCount = worksheet.Dimension.Columns;

            // Build header map: tên cột -> index
            var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int col = 1; col <= colCount; col++)
            {
                var header = worksheet.Cells[1, col].Text.Trim();
                if (!string.IsNullOrEmpty(header) && !headerMap.ContainsKey(header))
                    headerMap[header] = col;
            }

            // Hàm lấy giá trị cell theo tên cột
            string GetCell(int row, string colName)
            {
                return headerMap.ContainsKey(colName) ? worksheet.Cells[row, headerMap[colName]].Text.Trim() : "";
            }

            int successCount = 0;
            int skippedCount = 0;

            // Duyệt từng dòng dữ liệu
            for (int row = 2; row <= rowCount; row++)
            {
                try
                {
                    var name = GetCell(row, "Tên sản phẩm");
                    if (string.IsNullOrWhiteSpace(name))
                        continue; // bỏ qua dòng trống

                    // Kiểm tra xem slug đã tồn tại chưa
                    var slugBase = name.Replace(" ", "-");
                    var slug = slugBase;

                    if (_context.Products.AsNoTracking().Any(p => p.Slug == slug))
                    {
                        skippedCount++;
                        continue; // bỏ qua dòng trùng slug
                    }

                    var price = decimal.TryParse(GetCell(row, "Giá"), out var p) ? p : 0;
                    var capital = decimal.TryParse(GetCell(row, "Giá vốn"), out var c) ? c : 0;
                    var quantity = int.TryParse(GetCell(row, "Số lượng"), out var q) ? q : 0;
                    var description = GetCell(row, "Mô tả");
                    var image = GetCell(row, "Hình ảnh");

                    var product = new ProductModel
                    {
                        Name = name,
                        Price = price,
                        CapitalPrice = capital,
                        Quantity = quantity,
                        Description = description,
                        Image = image,
                        CategoryId = categoryId,
                        Slug = slug
                    };

                    _context.Products.Add(product);
                    successCount++;
                }
                catch
                {
                    // Bỏ qua dòng lỗi
                    continue;
                }
            }

            Console.WriteLine($"Import Excel xong: Thành công {successCount}, Bỏ qua {skippedCount}");
        }

        public void Save()
        {
            try
            {
                _context.SaveChanges();
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
            {
                // Bắt lỗi duplicate key hoặc lỗi DB khác
                throw new Exception("Lỗi khi lưu dữ liệu vào database: " + ex.Message, ex);
            }
        }
    }
}
