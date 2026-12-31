var homer = new Person { Name = "Homer", Salary = -500 };
homer.Salary.ShouldBePositive();