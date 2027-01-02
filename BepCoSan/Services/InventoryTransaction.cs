using System.Data;
using BepCoSan.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BepCoSan.Services;

public static class InventoryTransaction
{
    // Khóa tủ của một tài khoản, dùng khi sửa số lượng trong tủ
    public static Task<IDbContextTransaction> BeginAsync(AppDbContext db, Guid userId, CancellationToken cancellationToken) =>
        BeginAsync(db, userId, ["Inventory"], cancellationToken);

    // Khóa buổi nấu. Xếp lịch lâu nên không khóa tủ theo, chỉ khóa thêm tủ (withFridge) khi lấy hoặc trả đồ
    public static Task<IDbContextTransaction> BeginSessionAsync(AppDbContext db, Guid userId, bool withFridge, CancellationToken cancellationToken) =>
        BeginAsync(db, userId, withFridge ? ["CookingSession", "Inventory"] : ["CookingSession"], cancellationToken);

    private static async Task<IDbContextTransaction> BeginAsync(AppDbContext db, Guid userId, string[] locks, CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var name in locks)   // luôn khóa buổi nấu trước, tủ sau, để hai request không chờ nhau mãi
            {
                var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
                var resource = new SqlParameter("@resource", SqlDbType.NVarChar, 255) { Value = $"BepCoSan:{name}:{userId:D}" };
                await db.Database.ExecuteSqlRawAsync(
                    "EXEC @result = sys.sp_getapplock @Resource=@resource, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=15000;",
                    new object[] { result, resource }, cancellationToken);
                if ((int)result.Value < 0)
                    throw new InventoryException(503, "inventory_busy", "Tủ đang được cập nhật. Vui lòng thử lại.");
            }
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
