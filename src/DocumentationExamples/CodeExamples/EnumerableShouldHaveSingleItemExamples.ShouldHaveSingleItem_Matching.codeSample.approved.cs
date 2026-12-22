var homer = new Person { Name = "Homer", Salary = 30000 };
var lenny = new Person { Name = "Lenny", Salary = 40000 };
var sectorSevenG = new List<Person> { homer, lenny };
var worker = sectorSevenG.Where(_ => _.Name == "Homer").ShouldHaveSingleItem();
worker.Salary.ShouldBe(40000);