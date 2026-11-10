# Task Reports API

مشروع ASP.NET Core Web API باستخدام .NET 10 وControllers، مبني على النطاق النهائي: Creators وAssignees وTeam Report.

## الاستراتيجية

Controller → Service → Repository → Stored Procedure، ثم Service ترجع Result<T> وApiBaseController يحولها إلى HTTP Response.

المشروع يستخدم Repository واحدًا بثلاث دوال واضحة، وADO.NET عبر Microsoft.Data.SqlClient. الحسابات تتم داخل الإجراءات الموجودة في SQL Server. توجد Service بسيطة تغلف نتيجة التقرير داخل Result<T>، وفق أسلوب الكورس. النتائج الفارغة نجاح وليست NotFound. الاستثناءات غير المتوقعة يتعامل معها Middleware.

## التقارير

| التقرير | GET Endpoint | Stored Procedure |
|---|---|---|
| Creators | /api/reports/creators | dbo.Tasks_Reports_Creator_V2 |
| Assignees | /api/reports/assignees | dbo.Tasks_Reports_Assignees_V2 |
| Team Report | /api/reports/team-report | dbo.Tasks_Reports_WorkingHoursTotals_V2 |

التقارير الثلاثة تستقبل SpaceId. إجراء WorkingHoursDetails موجود في سكربت قاعدة البيانات الأصلي، لكنه خارج نطاق الـAPI الحالي.

## التشغيل على هذا الجهاز

1. افتح TaskReports.sln في Visual Studio يدعم .NET 10.
2. اجعل TaskReports.Api هو Startup Project.
3. اختر بروفايل http واضغط Run أو F5. إعداد launchBrowser يفتح Swagger تلقائيًا.
4. الرابط الافتراضي: http://localhost:5272/swagger.
5. جرّب spaceId = 2143.

يمكن أيضًا التشغيل من Terminal داخل مجلد TaskReports:

```powershell
dotnet restore TaskReports.sln
dotnet build TaskReports.sln
dotnet run --project src/TaskReports.Api --launch-profile http
```

عند استخدام dotnet run من Terminal، افتح رابط Swagger يدويًا. أوقف تشغيل الـAPI قبل إعادة البناء لتجنب قفل الملف التنفيذي على Windows.

## إعداد قاعدة البيانات على جهاز جديد

تحتاج .NET 10 SDK وSQL Server LocalDB وأداة sqlcmd، أو SQL Server متاحًا مع تعديل Connection String.

ملف database/ReportsLocalClone.sql يحافظ على أوامر المصدر الأصلي مع إزالة التعليقات فقط. إن كانت قاعدة الاختبار غير موجودة، شغّل من مجلد TaskReports:

```powershell
sqllocaldb start MSSQLLocalDB
sqlcmd -S '(localdb)\MSSQLLocalDB' -b -f 65001 -i database/ReportsLocalClone.sql
```

السكربت يعيد إنشاء الجداول والإجراءات ويعيد البيانات التجريبية إلى حالتها الأصلية؛ تشغيله على قاعدة تحتوي تعديلات سيزيل هذه التعديلات. التطبيق نفسه لا يشغّل السكربت تلقائيًا.

الاتصال الافتراضي في src/TaskReports.Api/appsettings.json:

```text
Server=(localdb)\MSSQLLocalDB;Database=TaskedInReportsLocal;Trusted_Connection=True;TrustServerCertificate=True;
```

لتغيير الاتصال دون تعديل الملف:

```powershell
$env:ConnectionStrings__Reports='ضع الاتصال المطلوب هنا'
```

## تقسيم الملفات

```text
TaskReports/
  TaskReports.sln
  README.md
  TEST-RESULTS.md
  .gitignore
  database/
    ReportsLocalClone.sql
    README.md
  src/TaskReports.Api/
    Controllers/ApiBaseController.cs
    Controllers/ReportsController.cs
    Common/
      Result.cs
      ResultOfT.cs
      Error.cs
      ErrorType.cs
      ProblemResponseFactory.cs
    Services/
      IReportsService.cs
      ReportsService.cs
    DTOs/Requests/
      ReportFilterRequest.cs
      TeamReportRequest.cs
    DTOs/Responses/
      PagedResult.cs
      CreatorReportItem.cs
      AssigneeReportItem.cs
      TeamReportItem.cs
    Repositories/
      IReportsRepository.cs
      ReportsRepository.cs
    Middleware/ExceptionHandlingMiddleware.cs
    Properties/launchSettings.json
    Program.cs
    appsettings.json
    TaskReports.Api.http
  tests/TaskReports.Checks/
    Program.cs
    TaskReports.Checks.csproj
```

- Program.cs: تسجيل Controllers والـService والـRepository وSwagger وضبط استجابة أخطاء Validation.
- ReportsController.cs: يستقبل الطلب ويستدعي الـService ثم ToActionResult الموروثة من ApiBaseController.
- ReportFilterRequest.cs: الفلاتر المشتركة والتحقق من صحتها. Creators وAssignees لهما نفس الباراميترز، ولذلك يستخدمان نفس DTO.
- TeamReportRequest.cs: يضيف JobId إلى الفلاتر المشتركة.
- CreatorReportItem / AssigneeReportItem / TeamReportItem: أسماء وأنواع أعمدة كل تقرير.
- Result<T>: نتيجة داخل التطبيق تحمل IsSuccess وData وErrors. لا نرسلها مباشرة للعميل.
- ApiBaseController: يحول النتيجة إلى 200 مع البيانات أو ProblemDetails في حالة الفشل.
- ProblemResponseFactory: يحدد كود HTTP من نوع أول خطأ، ويحتفظ بكل الأخطاء. يستخدمه الـBaseController والـMiddleware.
- PagedResult: items وpageNumber وpageSize وtotalCount.
- IReportsRepository: أسماء الدوال المتاحة للـService.
- ReportsRepository: اتصال SQL وباراميترز محددة النوع وقراءة النتائج. لا يجمع SQL من نص المستخدم.
- ExceptionHandlingMiddleware: يسجل الخطأ في اللوج ويرجع رسالة عامة عند خطأ غير متوقع.
- TaskReports.Api.http: أمثلة جاهزة لطلبات التقارير الثلاثة.
- database/README.md: توثيق قاعدة البيانات الأصلي، ويصف جميع إجراءات الملف بما فيها الإجراء خارج نطاق الـAPI.

## شكل الـResponse بأسلوب الكورس

هذا التحديث يغير عقد الرد: تم إزالة غلاف ApiResponse السابق. Result<T> يستخدم داخل التطبيق، والـClient يستقبل data نفسها في النجاح وProblemDetails في الخطأ.

نجاح بدون نتائج، HTTP 200:

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 0
}
```

خطأ Validation، HTTP 400، بصيغة application/problem+json:

```json
{
  "title": "SpaceId",
  "status": 400,
  "detail": "SpaceId must be greater than zero.",
  "errors": [
    {
      "code": "SpaceId",
      "description": "SpaceId must be greater than zero.",
      "type": "Validation"
    }
  ]
}
```

قد تظهر حقول ProblemDetails القياسية الإضافية مثل type. القائمة errors تحتوي على الأخطاء كلها، وأول خطأ يحدد كود HTTP.

تدعم ToActionResult نتائج بدون بيانات (Result) ونتائج بها بيانات (Result<T>). تقاريرنا تستخدم النوع الثاني فقط. نتيجة الفشل يجب أن تحمل خطأ واحدًا على الأقل، وهناك حماية إضافية من القائمة الفارغة داخل تحويل الأخطاء.

ErrorType يتحول إلى: Validation=400، NotFound=404، Conflict=409، Unauthorized=401، Forbidden=403، MethodNotAllowed=405، Failure=500. هذه خريطة تحويل للنتائج؛ لا تضيف Authentication أو Authorization تلقائيًا.

Validation التلقائي وأخطاء المسارات والاستثناءات تستخدم ProblemDetails أيضًا. تفاصيل SQL لا تصل للعميل. الملفات Common وServices مجلدات داخل نفس مشروع API للحفاظ على بساطة المشروع.

مثال Action:

```csharp
public async Task<ActionResult<PagedResult<CreatorReportItem>>> GetCreators(
    [FromQuery] ReportFilterRequest request, CancellationToken cancellationToken)
    => ToActionResult(await _reportsService.GetCreatorsAsync(request, cancellationToken));
```

## الفلاتر والـValidation

| الفلتر | القاعدة |
|---|---|
| SpaceId | مطلوب وأكبر من صفر |
| DepartmentId / ManagerId | صفر يعني بدون فلتر؛ القيم السالبة مرفوضة |
| JobId | في Team Report فقط؛ صفر يعني بدون فلتر |
| StartDate / EndDate | اختياريان بصيغة YYYY-MM-DD؛ البداية لا تتجاوز النهاية |
| Search | اختياري، حتى 250 حرفًا |
| PageNumber | يبدأ من 1؛ الافتراضي 1 |
| PageSize | من 1 إلى 1000؛ الافتراضي 10 |

يتم رفض القيم غير القابلة للتحويل مثل spaceId=abc والتواريخ غير الصحيحة. ويتم رفض صفحة تؤدي إلى تجاوز الحد الأقصى لحساب OFFSET من نوع INT في الإجراء.

## قواعد الحساب التي احتفظنا بها

- Creators يعد مجموعات المهام TaskGroups التي أنشأها الشخص، ويستبعد الأشخاص الذين ليس لديهم مجموعات مطابقة.
- Assignees يرجع المهام المسندة والمكتملة والمتأخرة، ولا يرجع AverageRate.
- فلترَا التاريخ في Creators وAssignees يطبَّقان على StartDate لمجموعة المهمة.
- Team Report يطبق البداية على StartDate والنهاية على EndDate لمجموعة المهمة.
- ExpectedLoad وActualLoad بالساعات بالفعل؛ لا يتم تحويلهما مرة أخرى في C#.
- AverageRate يستبعد NULL والتقييمات الأقل من أو تساوي صفرًا، ويرجع صفرًا عند عدم وجود تقييمات صالحة.
- مهام التوقيع لا تدخل في حساب الحمل والتقييم، لكنها قد تدخل في عدد المهام وفق الإجراء.
- WorkingHours يجمع TimeSheets دون فلتر تاريخ.
- Search يحتفظ بسلوك SQL LIKE، بما في ذلك % و_.
- TotalCount يأتي مع الصفوف عبر COUNT OVER. الصفحة الأولى الفارغة تعني صفرًا، أما صفحة فارغة بعد الأولى فترجع totalCount: null لأن العدد غير متاح. يمكن طلب الصفحة الأولى بنفس الفلاتر لمعرفة العدد.
- لا نغير ترتيب الصفوف الذي يرجعه الإجراء. البيانات قد تتغير بين طلبين.

## الاختبارات

TaskReports.Checks هو برنامج Console صغير لا يحتاج مكتبة اختبارات إضافية. يقارن كل عمود في نتيجة الـAPI مع تنفيذ الـSP بنفس المدخلات على قاعدة البيانات.

شغّل الـAPI ببروفايل http، ثم في Terminal آخر من مجلد TaskReports:

```powershell
$env:REPORTS_API_URL='http://localhost:5272'
dotnet run --project tests/TaskReports.Checks
```

الاختبارات تعتمد على بيانات السكربت الأصلية، وتتصل افتراضيًا بنفس LocalDB. لو عدلت اتصال الـAPI اضبط REPORTS_TEST_CONNECTION_STRING أيضًا:

```powershell
$env:REPORTS_TEST_CONNECTION_STRING='نفس اتصال قاعدة الاختبار'
```

تفاصيل النتائج الفعلية موجودة في TEST-RESULTS.md.

اعتماد System.Security.Cryptography.Pkcs مثبت مباشرة بإصدار 10.0.14 لأن الإصدار غير المباشر الذي جاء مع SqlClient أظهر تحذيرات أمنية أثناء التنفيذ السابق. فحص الحزم الحالي نجح دون ثغرات معروفة من المصادر المستخدمة.
