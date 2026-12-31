using System.Data;
using BepCoSan.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BepCoSan.Services;

public static class InventoryTransaction
{
    public static async Task<IDbContextTransaction> BeginAsync(AppDbContext db, Guid userId, CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
            var resource = new SqlParameter("@resource", SqlDbType.NVarChar, 255) { Value = $"BepCoSan:Inventory:{userId:D}" };
            await db.Database.ExecuteSqlRawAsync(
                "EXEC @result = sys.sp_getapplock @Resource=@resource, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=15000;",
                new object[] { result, resource }, cancellationToken);
            if ((int)result.Value < 0)
                throw new InventoryException(503, "inventory_busy", "Tủ đang được cập nhật. Vui lòng thử lại.");
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
