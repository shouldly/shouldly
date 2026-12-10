var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 0;
async Task payBonusAsync()
                {
                    await Task.Yield();
                    homer.Salary += homer.Salary / denominator;
                }
await Should.NotThrowAsync<DivideByZeroException>(() => payBonusAsync());