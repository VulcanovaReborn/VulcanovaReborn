using System.Linq;
using LiteDB;
using Vulcanova.Features.Grades;

namespace Vulcanova.Core.Data.Migrations;

public sealed class StoreGradeWeightsAsDecimals : LiteDbMigration
{
    protected override int ToVersion => 7;
    public override int RequiredVersion => 6;

    protected override void Up(ILiteDatabase db)
    {
        var grades = db.GetCollection(BsonMapper.Global.ResolveCollectionName(typeof(Grade)));

        foreach (var grade in grades.FindAll().ToArray())
        {
            if (grade[nameof(Grade.Column)] is BsonDocument column && column[nameof(Column.Weight)] is { IsNumber: true } weight)
            {
                column[nameof(Column.Weight)] = weight.AsDecimal;
                grades.Update(grade);
            }
        }
    }

    protected override void Down(ILiteDatabase db)
    {
    }
}
