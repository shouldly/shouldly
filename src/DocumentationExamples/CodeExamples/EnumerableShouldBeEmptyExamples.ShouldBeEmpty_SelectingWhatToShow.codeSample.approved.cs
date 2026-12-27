var homer = new Person { Name = "Homer", Salary = 30000 };
var mrBurns = new Person { Name = "Mr. Burns", Salary = 1000000 };
var powerPlant = new List<Person> { homer, mrBurns };
var overpaid = powerPlant.Where(_ => _.Salary > 50000);
overpaid.Select(_ => $"{_.Name}: {_.Salary}").ShouldBeEmpty();