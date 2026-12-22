using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


// gpa > 2


// selectMany => allow projection
// source => studentProfile
// target => ernrollments

var names = db.DepartmentList
    .Where(d => d.Code == "CS")
    .SelectMany(d => d.Courses)
    .SelectMany(c => c.Sections)
    .Where(s => s.Term.TermCode == "2026-SPRING")
    .SelectMany(s => s.Instructors)
    .Select(t => t.Instructor.User.FirstName)
    .Distinct();






//Q01
//method syntax
var today = new DateTime(2026, 3, 15);
var studentNotLoggedIn = db.StudentList
       .Where(student => student.User != null && student.AdmissionDate.Year == 2025
              && (student.User.LastLoginAtUtc != null || student.User.LastLoginAtUtc <= (today.AddDays(-30)))
       )
       .OrderByDescending(student => student.User.LastLoginAtUtc == null)
       .ThenBy(student => student.User.LastLoginAtUtc)
       .Select(student => new
       {
           student.StudentNumber,
           FullName = $"{student.User.FirstName} {student.User.LastName}",
           LastLogin = student.User.LastLoginAtUtc.HasValue
            ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")
            : "never"
       })
    .ToList();

foreach (var student in studentNotLoggedIn)
{
    Console.WriteLine($"StudentNumber: {student.StudentNumber}, FullName: {student.FullName}, LastLogin: {student.LastLogin}");
}


//query
var queryStudent= (from student in db.StudentList
                   where student.User != null
                      && student.AdmissionDate.Year == 2025
                      && (student.User.LastLoginAtUtc == null || student.User.LastLoginAtUtc <= (today.AddDays(-30)))
                      orderby student.User.LastLoginAtUtc == null descending,
             student.User.LastLoginAtUtc ascending
                   select new
                          {
                              student.StudentNumber,
                              FullName = $"{student.User.FirstName} {student.User.LastName}",
                              LastLogin = student.User.LastLoginAtUtc.HasValue
                           ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")
                           : "never"
                          })
    .ToList();
foreach (var student in queryStudent)
{
    Console.WriteLine($"StudentNumber: {student.StudentNumber}, FullName: {student.FullName}, LastLogin: {student.LastLogin}");
}

//Q02
//method syntax
var cs101Course = db.CourseList
    .FirstOrDefault(course => course.Code == "CS101");

var firstModule = db.CourseModuleList
    .Where(moduleItem => cs101Course != null && moduleItem.CourseId == cs101Course.Id)
    .OrderBy(CourseModule => CourseModule.Id)
    .FirstOrDefault();

var q02MethodLessons = db.LessonList
    .Where(lesson => firstModule != null && lesson.ModuleId == firstModule.Id)
    .OrderBy(lesson => lesson.SortOrder)
    .Select(lesson => new
    {
        lesson.SortOrder,
        lesson.Title,
        Minutes = (int)(lesson.EstimatedMinutes ?? 0)
    })
    .ToList();

var q02MethodTotalMinutes = q02MethodLessons.Sum(lesson => lesson.Minutes);

//query syntax

var q02QueryLessons =
    (from lesson in db.LessonList
     where firstModule != null && lesson.ModuleId == firstModule.Id
     orderby lesson.SortOrder
     select new
     {
         lesson.SortOrder,
         lesson.Title,
         Minutes = (int)(lesson.EstimatedMinutes ?? 0)
     })
    .ToList();

var q02QueryTotalMinutes = q02QueryLessons.Sum(lesson => lesson.Minutes);


for (var index = 0; index < q02MethodLessons.Count; index++)
{
    var lesson = q02MethodLessons[index];
    Console.WriteLine($"{index + 1}. CS101 M1L{lesson.SortOrder}: {lesson.Title} ({lesson.Minutes} min)");
}
Console.WriteLine($"Total: {q02MethodTotalMinutes} min");


// Q03
//method syntax
var emptySections = db.SectionList
       .Where(sectionItem => sectionItem.Term != null
        && sectionItem.Term.TermCode == "2026-SPRING"
        && !db.EnrollmentList.Any(enrollment => enrollment.SectionId == sectionItem.Id))
    .OrderBy(sectionItem => sectionItem.SectionCode)
    .Select(sectionItem => new
    {
        Code = sectionItem.SectionCode,
        CourseTitle = sectionItem.Course.Title,
        sectionItem.Capacity
    })
    .ToList();
foreach (var sectionItem in emptySections)
{
    Console.WriteLine($"{sectionItem.Code}  {sectionItem.CourseTitle}  (capacity {sectionItem.Capacity})");
}

// Q04
var mostSeniorInstructors = db.InstructorList
    .Where(instructor => instructor.User != null
    && instructor.Department != null
    && instructor.Department.Code == "SE")
   .OrderBy(instructor => instructor.HireDate)
   .Take(5)
   .Select(instructor => new
   {
       HireDateText = instructor.HireDate.ToString("yyyy-MM-dd"),
       FullName = $"{instructor.User.FirstName} {instructor.User.LastName}",
       Title = instructor.AcademicTitle
   })
    .ToList();

foreach (var instructor in mostSeniorInstructors)
{
    Console.WriteLine($"{instructor.HireDateText}  {instructor.FullName}, {instructor.Title}");
}


// Q05
var dayOrder = new Dictionary<char, int>
{
    ['S'] = 0,
    ['M'] = 1,
    ['T'] = 2,
    ['W'] = 3,
    ['R'] = 4,
    ['F'] = 5,
    ['A'] = 6
};
var enrolledSectionIds = db.EnrollmentList
    .Where(enrollment => enrollment.Student != null
        && enrollment.Student.StudentNumber == "S202500108"
        && enrollment.Section != null
        && enrollment.Section.Term != null
        && enrollment.Section.Term.TermCode == "2026-SPRING")
    .Select(enrollment => enrollment.SectionId)
    .Distinct()
    .ToList();

var q05Schedule = db.SectionMeetingSlotList
    .Where(slot => enrolledSectionIds.Contains(slot.SectionId)
        && slot.Section != null
        && slot.Section.Course != null)
    .OrderBy(slot => dayOrder.GetValueOrDefault(slot.DayCode, 99))
    .ThenBy(slot => slot.StartTime)
    .Select(slot => new
    {
        slot.DayCode,
        slot.StartTime,
        slot.EndTime,
        CourseCode = slot.Section.Course.Code,
        CourseTitle = slot.Section.Course.Title
    })
    .ToList();

foreach (var item in q05Schedule)
{
    Console.WriteLine($"{item.DayCode} {item.StartTime:HH:mm}-{item.EndTime:HH:mm}  {item.CourseCode} {item.CourseTitle}");
}


// Q06
var today = new DateTime(2026, 3, 15);

var instructorSectionIds = db.SectionInstructorList
    .Where(assignment => assignment.Instructor != null
        && assignment.Instructor.EmployeeNumber == "EMP-2015-1000"
        && assignment.Section != null
        && assignment.Section.Term != null
        && assignment.Section.Term.TermCode == "2026-SPRING")
    .Select(assignment => assignment.SectionId)
    .Distinct()
    .ToList();

var q06Sections = db.SectionList
    .Where(sectionItem => instructorSectionIds.Contains(sectionItem.Id))
    .Select(sectionItem =>
    {
        var sectionEnrollments = db.EnrollmentList
            .Where(enrollment => enrollment.SectionId == sectionItem.Id)
            .ToList();

        var enrolledCount = sectionEnrollments.Count;
        var waitlistCount = 0;
        var capacity = sectionItem.Capacity;
        var fillPercent = capacity > 0 ? (int)Math.Round(enrolledCount * 100.0 / capacity) : 0;

        return new
        {
            Code = sectionItem.SectionCode,
            Enrolled = enrolledCount,
            Capacity = capacity,
            FillPercent = fillPercent,
            Waitlist = waitlistCount
        };
    })
    .OrderByDescending(item => item.FillPercent)
    .ThenByDescending(item => item.Enrolled)
    .ToList();

foreach (var item in q06Sections)
{
    Console.WriteLine($"{item.Code,-14} {item.Enrolled}/{item.Capacity} ({item.FillPercent}%)  waitlist {item.Waitlist}");
}

// Q07
var q07PaymentSummary = db.PaymentMethodList
    .Where(method => method != null)
    .Select(method =>
    {
        var methodPayments = db.PaymentList
            .Where(payment => payment != null && payment.PaymentMethodId == method.Id)
            .ToList();

        var totalCollected = methodPayments.Sum(payment => payment.Amount);
        var largestPayment = methodPayments.Count > 0
            ? methodPayments.Max(payment => payment.Amount)
            : 0m;

        return new
        {
            MethodName = method.Name,
            TotalCollected = totalCollected,
            LargestPayment = largestPayment
        };
    })
    .OrderByDescending(summary => summary.TotalCollected)
    .ToList();

foreach (var summary in q07PaymentSummary)
{
    Console.WriteLine($"{summary.MethodName,-34} {summary.TotalCollected:N0} EGP   largest {summary.LargestPayment:N0}");
}

// Q08
var busyInstructorIdsThisTerm = db.SectionInstructorList
    .Where(assignment => assignment != null
        && assignment.Section != null
        && assignment.Section.Term != null
        && assignment.Section.Term.TermCode == "2026-SPRING")
    .Select(assignment => assignment.InstructorId)
    .Distinct()
    .ToList();

var q08FreeInstructors = db.InstructorList
    .Where(instructor => instructor != null
        && instructor.User != null
        && instructor.Department != null
        && !busyInstructorIdsThisTerm.Contains(instructor.Id))
    .OrderBy(instructor => instructor.Department.Code)
    .ThenBy(instructor => instructor.User.FirstName)
    .ThenBy(instructor => instructor.User.LastName)
    .Select(instructor => new
    {
        DeptCode = instructor.Department.Code,
        FullName = $"{instructor.User.FirstName} {instructor.User.LastName}",
        Title = instructor.AcademicTitle
    })
    .ToList();

foreach (var instructor in q08FreeInstructors)
{
    Console.WriteLine($"{instructor.DeptCode,-3} {instructor.FullName} ({instructor.Title})");
}

// Q09 
var searchTerm = "data";

var courseMatches = db.CourseList
    .Where(courseItem => courseItem != null
        && (courseItem.Code.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            || courseItem.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
    .Select(courseItem => new
    {
        Kind = "Course",
        Code = courseItem.Code,
        Title = courseItem.Title
    });

var programMatches = db.ProgramList
    .Where(programItem => programItem != null
        && (programItem.Code.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            || programItem.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
    .Select(programItem => new
    {
        Kind = "Program",
        Code = programItem.Code,
        Title = programItem.Name
    });

var departmentMatches = db.DepartmentList
    .Where(departmentItem => departmentItem != null
        && (departmentItem.Code.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            || departmentItem.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
    .Select(departmentItem => new
    {
        Kind = "Department",
        Code = departmentItem.Code,
        Title = departmentItem.Name
    });

var q09MixedResults = courseMatches
    .Concat(programMatches)
    .Concat(departmentMatches)
    .ToList();

var q09CoursesTab = q09MixedResults
    .Where(resultItem => resultItem.Kind == "Course")
    .OrderBy(resultItem => resultItem.Code)
    .ToList();

Console.WriteLine($"{q09MixedResults.Count} results; Courses tab:");
foreach (var courseItem in q09CoursesTab)
{
    Console.WriteLine($"{courseItem.Code} {courseItem.Title}");
}

// Q10
var q10Promotions = db.SectionList
    .Where(sectionItem => sectionItem != null
        && sectionItem.Term != null
        && sectionItem.Term.TermCode == "2026-SPRING")
    .Select(sectionItem =>
    {
        var sectionEnrollments = db.EnrollmentList
            .Where(enrollment => enrollment != null && enrollment.SectionId == sectionItem.Id)
            .ToList();

        var activeEnrolledCount = sectionEnrollments
            .Count(enrollment => enrollment.Status != null
                && enrollment.Status.Code != "WAITLIST"
                && enrollment.Status.Code != "DROPPED"
                && enrollment.Status.Code != "CANCELLED");

        var nextWaitlisted = sectionEnrollments
            .Where(enrollment => enrollment.Student != null
                && enrollment.Status != null
                && enrollment.Status.Code == "WAITLIST")
            .OrderBy(enrollment => enrollment.Id)
            .FirstOrDefault();

        return new
        {
            SectionCode = sectionItem.SectionCode,
            HasFreeSeats = activeEnrolledCount < sectionItem.Capacity,
            StudentNumber = nextWaitlisted?.Student?.StudentNumber,
            WaitlistPosition = 1
        };
    })
    .Where(item => item.HasFreeSeats && item.StudentNumber != null)
    .OrderBy(item => item.SectionCode)
    .ToList();

foreach (var item in q10Promotions)
{
    Console.WriteLine($"{item.SectionCode}: promote {item.StudentNumber} (waitlist #{item.WaitlistPosition})");
}

// Q11 
const int rosterPageSize = 10;
const int rosterPageNumber = 2;

var q11RosterPage = db.EnrollmentList
    .Where(enrollment => enrollment != null
        && enrollment.Section != null
        && enrollment.Section.SectionCode == "CS101-T6-S1"
        && enrollment.Student != null
        && enrollment.Student.User != null)
    .OrderBy(enrollment => enrollment.Student.User.LastName)
    .ThenBy(enrollment => enrollment.Student.User.FirstName)
    .Skip((rosterPageNumber - 1) * rosterPageSize)
    .Take(rosterPageSize)
    .Select(enrollment => $"{enrollment.Student.User.LastName}, {enrollment.Student.User.FirstName}")
    .ToList();


Console.WriteLine(string.Join(" | ", q11RosterPage));

// Q12
var targetInvoiceNumber = "INV-2026-SPRING-S202100014";

var targetInvoice = db.InvoiceList
    .FirstOrDefault(invoiceItem => invoiceItem != null
        && invoiceItem.InvoiceNumber == targetInvoiceNumber);

var q12InvoiceLines = db.InvoiceItemList
    .Where(lineItem => lineItem != null
        && targetInvoice != null
        && lineItem.InvoiceId == targetInvoice.Id)
    .OrderBy(lineItem => lineItem.Id)
    .Select(lineItem => new
    {
        Description = lineItem.Description,
        Amount = lineItem.LineAmount
    })
    .ToList();

var q12Total = q12InvoiceLines.Sum(lineItem => lineItem.Amount);

var q12Paid = db.PaymentList
    .Where(paymentItem => paymentItem != null
        && targetInvoice != null
        && paymentItem.InvoiceId == targetInvoice.Id)
    .Sum(paymentItem => paymentItem.Amount);

var q12Remaining = q12Total - q12Paid;


foreach (var lineItem in q12InvoiceLines)
{
    Console.WriteLine($"{lineItem.Description,-34} {lineItem.Amount}");
}
Console.WriteLine($"Total {q12Total}  Paid {q12Paid:0.0}  Remaining {q12Remaining:0.0}");

// Q13
const int emailBatchSize = 100;

var paidByInvoiceId = db.PaymentList
    .Where(paymentItem => paymentItem != null)
    .GroupBy(paymentItem => paymentItem.InvoiceId)
    .ToDictionary(group => group.Key, group => group.Sum(paymentItem => paymentItem.Amount));

var unpaidStudentEmails = db.InvoiceList
    .Where(invoiceItem => invoiceItem != null
        && invoiceItem.Student != null
        && invoiceItem.Student.User != null
        && !string.IsNullOrWhiteSpace(invoiceItem.Student.User.Email))
    .Where(invoiceItem =>
    {
        var invoiceTotal = db.InvoiceItemList
            .Where(lineItem => lineItem != null && lineItem.InvoiceId == invoiceItem.Id)
            .Sum(lineItem => lineItem.LineAmount);

        var paidAmount = paidByInvoiceId.GetValueOrDefault(invoiceItem.Id, 0m);
        return paidAmount < invoiceTotal;
    })
    .Select(invoiceItem => invoiceItem.Student.User.Email)
    .Distinct()
    .OrderBy(email => email)
    .ToList();

var emailBatches = unpaidStudentEmails
    .Chunk(emailBatchSize)
    .ToList();

foreach (var batchEmails in emailBatches)
{
    Console.WriteLine($"batch of {batchEmails.Length}: {batchEmails.First()} .. {batchEmails.Last()}");
}

// Q14
const string targetStudentNumber = "S202400059";

var advisorStudent = db.StudentList
    .FirstOrDefault(studentItem => studentItem != null
        && studentItem.StudentNumber == targetStudentNumber);
var passedEnrollments = db.EnrollmentList
    .Where(enrollmentItem => enrollmentItem != null
        && advisorStudent != null
        && enrollmentItem.StudentId == advisorStudent.Id
        && enrollmentItem.Section != null
        && enrollmentItem.FinalScore.HasValue
        && enrollmentItem.FinalScore.Value >= 50m)
    .ToList();

var passedCourseIds = passedEnrollments
    .Select(enrollmentItem => enrollmentItem.Section.CourseId)
    .Distinct()
    .ToList();

var bestGradeByCourseId = passedEnrollments
    .GroupBy(enrollmentItem => enrollmentItem.Section.CourseId)
    .ToDictionary(
        groupItem => groupItem.Key,
        groupItem => groupItem.Max(enrollmentItem => enrollmentItem.FinalScore ?? 0m));

var advisorProgramIds = advisorStudent?.Memberships
    .Where(membershipItem => membershipItem != null)
    .Select(membershipItem => membershipItem.ProgramId)
    .Distinct()
    .ToList() ?? [];

var programCourseIds = db.ProgramCourseList
    .Where(programCourseItem => programCourseItem != null
        && advisorStudent != null
       && advisorProgramIds.Contains(programCourseItem.ProgramId))
    .Select(programCourseItem => programCourseItem.CourseId)
    .Distinct()
    .ToList();

var q14EligibleCourses = db.CourseList
    .Where(courseItem => courseItem != null
        && programCourseIds.Contains(courseItem.Id)
        && !passedCourseIds.Contains(courseItem.Id))
    .Where(courseItem =>
    {
        var coursePrerequisites = db.CoursePrerequisiteList
            .Where(prereqItem => prereqItem != null && prereqItem.CourseId == courseItem.Id)
            .ToList();

        return coursePrerequisites.All(prereqItem =>
            bestGradeByCourseId.ContainsKey(prereqItem.PrerequisiteCourseId)
            && bestGradeByCourseId[prereqItem.PrerequisiteCourseId] >= prereqItem.MinimumGradePercent);
    })
    .OrderBy(courseItem => courseItem.Code)
    .ToList();

var advisorProgramCode = db.ProgramList
    .FirstOrDefault(programItem => programItem != null && advisorProgramIds.Contains(programItem.Id))
    ?.Code;
Console.WriteLine($"{advisorProgramCode}, passed {passedCourseIds.Count} courses");
Console.WriteLine(string.Join(", ", q14EligibleCourses.Select(courseItem => courseItem.Code)));


// Q15
const string targetTermCode = "2026-SPRING";
const decimal probationGpaThreshold = 2.0m;

var probationStudents = db.StudentList
    .Where(studentItem => studentItem != null
        && studentItem.CurrentGpa.HasValue
        && studentItem.CurrentGpa.Value < probationGpaThreshold)
    .ToList();

var probationStudentById = probationStudents
    .ToDictionary(studentItem => studentItem.Id);

var absentEnrollmentIds = db.AttendanceRecordList
    .Where(attendanceItem => attendanceItem != null
        && attendanceItem.AttendanceStatus != null
        && attendanceItem.AttendanceStatus.Name == "Absent")
    .Select(attendanceItem => attendanceItem.EnrollmentId)
    .Distinct()
    .ToHashSet();

var q15Rows = db.EnrollmentList
    .Where(enrollmentItem => enrollmentItem != null
        && probationStudentById.ContainsKey(enrollmentItem.StudentId)
        && absentEnrollmentIds.Contains(enrollmentItem.Id)
        && enrollmentItem.Section != null
        && enrollmentItem.Section.Course != null
        && enrollmentItem.Section.Term != null
        && enrollmentItem.Section.Term.TermCode == targetTermCode)
    .Select(enrollmentItem => new
    {
        StudentNumber = probationStudentById[enrollmentItem.StudentId].StudentNumber,
        CurrentGpa = probationStudentById[enrollmentItem.StudentId].CurrentGpa,
        CourseCode = enrollmentItem.Section.Course.Code
    })
    .Distinct()
    .OrderBy(rowItem => rowItem.StudentNumber)
    .ThenBy(rowItem => rowItem.CourseCode)
    .ToList();


foreach (var rowItem in q15Rows)
{
    Console.WriteLine($"{rowItem.StudentNumber} {rowItem.CurrentGpa:0.00} {rowItem.CourseCode}");
}

// Q16
const string awardTermCode = "2025-SPRING";

var sessionCountBySectionId = db.AttendanceSessionList
    .Where(sessionItem => sessionItem != null)
    .GroupBy(sessionItem => sessionItem.SectionId)
    .ToDictionary(groupItem => groupItem.Key, groupItem => groupItem.Count());

var attendanceRecordsByEnrollmentId = db.AttendanceRecordList
    .Where(recordItem => recordItem != null)
    .GroupBy(recordItem => recordItem.EnrollmentId)
    .ToDictionary(groupItem => groupItem.Key, groupItem => groupItem.ToList());

var q16Awards = db.EnrollmentList
    .Where(enrollmentItem => enrollmentItem != null
        && enrollmentItem.Section != null
        && enrollmentItem.Section.Term != null
        && enrollmentItem.Section.Term.TermCode == awardTermCode
        && enrollmentItem.Section.Course != null
        && enrollmentItem.Student != null)
    .Where(enrollmentItem =>
    {
        var sectionId = enrollmentItem.SectionId;
        if (!sessionCountBySectionId.TryGetValue(sectionId, out var totalSessions) || totalSessions == 0)
        {
            return false;
        }

        if (!attendanceRecordsByEnrollmentId.TryGetValue(enrollmentItem.Id, out var records))
        {
            return false;
        }

        var distinctSessionsCount = records
            .Select(recordItem => recordItem.AttendanceSessionId)
            .Distinct()
            .Count();

        var hasNoAbsenceOrLate = records.All(recordItem =>
            recordItem.MinutesLate == 0
            && recordItem.AttendanceStatus != null
            && recordItem.AttendanceStatus.Name != "Absent");

        return distinctSessionsCount >= totalSessions && hasNoAbsenceOrLate;
    })
    .Select(enrollmentItem => new
    {
        StudentNumber = enrollmentItem.Student.StudentNumber,
        CourseCode = enrollmentItem.Section.Course.Code,
        SessionCount = sessionCountBySectionId[enrollmentItem.SectionId]
    })
    .Distinct()
    .OrderBy(awardItem => awardItem.StudentNumber)
    .ThenBy(awardItem => awardItem.CourseCode)
    .ToList();


foreach (var awardItem in q16Awards)
{
    Console.WriteLine($"{awardItem.StudentNumber}  {awardItem.CourseCode,-6} ({awardItem.SessionCount} sessions)");
}

// Q17
const decimal riskGpaThreshold = 2.0m;

var currentTermIds = db.AcademicTermList
    .Where(termItem => termItem != null
        && (termItem.TermCode == "2026-SPRING"))
    .Select(termItem => termItem.Id)
    .ToHashSet();

var currentlyEnrolledStudentIds = db.EnrollmentList
    .Where(enrollmentItem => enrollmentItem != null
        && enrollmentItem.Section != null
        && currentTermIds.Contains(enrollmentItem.Section.TermId)
        && enrollmentItem.CompletedAtUtc == null
        && (enrollmentItem.EnrollmentStatus == null
            || enrollmentItem.EnrollmentStatus.Name == "Enrolled"
            || enrollmentItem.EnrollmentStatus.Name == "Active"))
    .Select(enrollmentItem => enrollmentItem.StudentId)
    .Distinct()
    .ToHashSet();

var invoiceTotalByInvoiceId = db.InvoiceItemList
    .Where(lineItem => lineItem != null)
    .GroupBy(lineItem => lineItem.InvoiceId)
    .ToDictionary(
        groupItem => groupItem.Key,
        groupItem => groupItem.Sum(lineItem =>
            lineItem.LineAmount ?? (lineItem.Quantity * lineItem.UnitPrice)));

var paidTotalByInvoiceId = db.PaymentList
    .Where(paymentItem => paymentItem != null)
    .GroupBy(paymentItem => paymentItem.InvoiceId)
    .ToDictionary(
        groupItem => groupItem.Key,
        groupItem => groupItem.Sum(paymentItem => paymentItem.Amount));

var remainingDebtByStudentId = db.InvoiceList
    .Where(invoiceItem => invoiceItem != null)
    .GroupBy(invoiceItem => invoiceItem.StudentId)
    .ToDictionary(
        groupItem => groupItem.Key,
        groupItem => groupItem.Sum(invoiceItem =>
            invoiceTotalByInvoiceId.GetValueOrDefault(invoiceItem.Id, 0m)
            - paidTotalByInvoiceId.GetValueOrDefault(invoiceItem.Id, 0m)));

var q17AtRiskStudents = db.StudentList
    .Where(studentItem => studentItem != null
        && studentItem.CurrentGpa.HasValue
        && studentItem.CurrentGpa.Value < riskGpaThreshold
        && currentlyEnrolledStudentIds.Contains(studentItem.Id)
        && remainingDebtByStudentId.TryGetValue(studentItem.Id, out var studentDebt)
        && studentDebt > 0m)
    .Select(studentItem => new
    {
        StudentNumber = studentItem.StudentNumber,
        CurrentGpa = studentItem.CurrentGpa!.Value,
        Owes = remainingDebtByStudentId[studentItem.Id]
    })
    .OrderBy(riskItem => riskItem.CurrentGpa)
    .ThenByDescending(riskItem => riskItem.Owes)
    .ToList();


foreach (var riskItem in q17AtRiskStudents)
{
    Console.WriteLine($"{riskItem.StudentNumber}  GPA {riskItem.CurrentGpa:0.00}  owes {riskItem.Owes:0.#}");
}

// Q18
const string hardestCoursesTermCode = "2025-SPRING";

var q18HardestCourses = db.EnrollmentList
    .Where(enrollmentItem => enrollmentItem != null
        && enrollmentItem.FinalScore.HasValue
        && enrollmentItem.Section != null
        && enrollmentItem.Section.Term != null
        && enrollmentItem.Section.Term.TermCode == hardestCoursesTermCode
        && enrollmentItem.Section.Course != null)
    .GroupBy(enrollmentItem => enrollmentItem.Section.Course.Code)
    .Select(courseGroup => new
    {
        CourseCode = courseGroup.Key,
        AverageScore = courseGroup.Average(enrollmentItem => enrollmentItem.FinalScore!.Value),
        MinScore = courseGroup.Min(enrollmentItem => enrollmentItem.FinalScore!.Value),
        MaxScore = courseGroup.Max(enrollmentItem => enrollmentItem.FinalScore!.Value)
    })
    .OrderBy(courseStats => courseStats.AverageScore)
    .Take(5)
    .ToList();


foreach (var courseStats in q18HardestCourses)
{
    Console.WriteLine($"{courseStats.CourseCode,-6} avg {courseStats.AverageScore:0.00}  min {courseStats.MinScore:0.00}  max {courseStats.MaxScore:0.00}");
}

// Q19
const string targetStudentNumber = "S202300178";

var targetStudent = db.StudentList
    .FirstOrDefault(studentItem => studentItem != null && studentItem.StudentNumber == targetStudentNumber);

var q19Transcript = db.EnrollmentList
    .Where(enrollmentItem => enrollmentItem != null
        && targetStudent != null
        && enrollmentItem.StudentId == targetStudent.Id
        && enrollmentItem.Section != null
        && enrollmentItem.Section.Term != null
        && enrollmentItem.Section.Course != null
        && (!string.IsNullOrWhiteSpace(enrollmentItem.FinalGrade) || enrollmentItem.FinalScore.HasValue))
    .Select(enrollmentItem => new
    {
        TermCode = enrollmentItem.Section.Term.TermCode,
        CourseCode = enrollmentItem.Section.Course.Code,
        Grade = enrollmentItem.FinalGrade ?? "-",
        Score = enrollmentItem.FinalScore,
        CreditHours = enrollmentItem.Section.Course.CreditHours,
        IsPassed = (enrollmentItem.FinalScore.HasValue && enrollmentItem.FinalScore.Value >= 50m)
            || (!string.IsNullOrWhiteSpace(enrollmentItem.FinalGrade)
                && !string.Equals(enrollmentItem.FinalGrade.Trim(), "F", StringComparison.OrdinalIgnoreCase))
    })
    .OrderBy(rowItem => rowItem.TermCode)
    .ThenBy(rowItem => rowItem.CourseCode)
    .ToList();

var earnedCredits = q19Transcript
    .Where(rowItem => rowItem.IsPassed)
    .Sum(rowItem => rowItem.CreditHours);

var lastTermStudied = q19Transcript
    .Select(rowItem => rowItem.TermCode)
    .OrderBy(termCode => termCode)
    .LastOrDefault() ?? "N/A";


foreach (var rowItem in q19Transcript)
{
    Console.WriteLine($"{rowItem.TermCode,-10} {rowItem.CourseCode,-6} {rowItem.Grade,-3} {rowItem.CreditHours}h");
}
Console.WriteLine($"Credits earned: {earnedCredits}h | Last term studied: {lastTermStudied}");

// Q20
const string demandTermCode = "2026-SPRING";
const decimal occupancyThreshold = 0.80m;

var enrollmentCountBySectionId = db.EnrollmentList
    .Where(enrollmentItem => enrollmentItem != null)
    .GroupBy(enrollmentItem => enrollmentItem.SectionId)
    .ToDictionary(groupItem => groupItem.Key, groupItem => groupItem.Count());

var waitlistedSectionIds = db.EnrollmentList
    .Where(enrollmentItem => enrollmentItem != null
        && (enrollmentItem.WaitlistPosition.HasValue
            || (enrollmentItem.EnrollmentStatus != null
                && enrollmentItem.EnrollmentStatus.Name == "Waitlisted"))) 
    .Select(enrollmentItem => enrollmentItem.SectionId)
    .Distinct()
    .ToHashSet();

var springSections = db.SectionList
    .Where(sectionItem => sectionItem != null
        && sectionItem.Term != null
        && sectionItem.Term.TermCode == demandTermCode
        && sectionItem.Course != null
        && sectionItem.Capacity > 0)
    .ToList();

var q20CoursesNeedingSection = springSections
    .GroupBy(sectionItem => sectionItem.Course.Code)
    .Where(courseGroup =>
        courseGroup.All(sectionItem =>
        {
            var enrolledCount = enrollmentCountBySectionId.GetValueOrDefault(sectionItem.Id, 0);
            var occupancyRate = (decimal)enrolledCount / sectionItem.Capacity;
            return occupancyRate >= occupancyThreshold;
        })
        && courseGroup.Any(sectionItem => waitlistedSectionIds.Contains(sectionItem.Id)))
    .Select(courseGroup => new
    {
        CourseCode = courseGroup.Key,
        SectionCount = courseGroup.Count()
    })
    .OrderBy(courseDemand => courseDemand.CourseCode)
    .ToList();

foreach (var courseDemand in q20CoursesNeedingSection)
{
    Console.WriteLine($"{courseDemand.CourseCode}: {courseDemand.SectionCount} sections");
}