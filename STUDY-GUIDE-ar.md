# دليل مراجعة عربي: مشروع CQRS

ده دليل مختصر يشرح نفس المشروع اللي في المستودع، لكن بالعربي وبنفس ترتيب القراءة.
الهدف إنك تقدر تراجع منه قبل مقابلة أو قبل ما تشرح المشروع لحد.

المشروع: API صغير بيعمل CRUD على منتجات (منتج، سعر، مخزون، تصنيف)، ومبني بطريقة CQRS
مع MediatR و EF Core و SQLite. مفيش ميكروسيرفسز ولا Docker ولا رسائل، عشان التركيز يبقى
على الفكرة نفسها.

---

## ١. CQRS يعني إيه

CQRS اختصار **Command Query Responsibility Segregation**، ومعناه: افصل الموديل اللي
بيغيّر البيانات عن الموديل اللي بيقراها.

- **Command**: طلب بيغيّر حاجة، ويرجع نتيجة بسيطة (زي الـ id الجديد، أو كمية المخزون
  بعد التعديل).
- **Query**: طلب بيقرا بس، ويرجع البيانات نفسها.

السبب مش إن نفصل كل حاجة لمشروعين، السبب إن القراءة والكتابة احتياجاتهم مختلفة:
الكتابة محتاجة قواعد واتساق والكيان كامل، والقراءة محتاجة شكل مسطح وسريع على مقاس شاشة
معيّنة، وأحيانًا تجميع من أكتر من جدول. CQRS بيخلي كل ناحية تتبني على مقاس شغلها.

المشروع ده بيعمل خطوة زيادة عن معظم الشروحات: جانب القراءة مش بيقرا من جداول الكتابة
خالص. الأوامر بتنسخ كل تغيير في جدول قراءة صغير، وكل الاستعلامات بتقرا من الجدول ده
بس.

---

## ٢. تشغيل المشروع

محتاج `.NET 8 SDK` بس.

```bash
dotnet restore
dotnet run --project src/CqrsDemo.Api
```

بعدها افتح `http://localhost:5080/swagger` وجرب من الصفحة.

أول تشغيل بيعمل ملف `cqrs-demo.db` وبيحط فيه ٣ تصنيفات و٨ منتجات، فالـ GET بيرجع بيانات
من أول لحظة. عايز تبدأ من الأول؟ اقفل التطبيق وامسح الملف.

تشغيل الاختبارات:

```bash
dotnet test
```

المفروض تشوف ١٣ اختبار ناجح.

---

## ٣. هيكل المشروع

- `src/CqrsDemo.Domain/` — القواعد والكيان، من غير أي اعتماديات.
- `src/CqrsDemo.Application/` — الأوامر والاستعلامات والـ handlers والـ validators.
- `src/CqrsDemo.Infrastructure/` — EF Core و SQLite والـ DbContexts.
- `src/CqrsDemo.Api/` — طبقة HTTP بس، والـ endpoints رفيعة.
- `tests/CqrsDemo.Tests/` — اختبارات للـ handlers والـ validators.

جوه `Application` كل أمر أو استعلام ليه فولدر لوحده فيه تلات ملفات: الأمر نفسه، الـ
handler، والـ validator. لما تفتح `Commands/AdjustStock` بتلاقي كل حاجة الأمر محتاجها في
مكان واحد.

---

## ٤. رحلة الأمر: `POST /api/products`

اتبع الخطوات دي في الكود بالترتيب:

1. **`Program.cs`** بيسجل الـ Application (MediatR + FluentValidation)، والـ
   Infrastructure (الـ DbContexts)، والـ middleware بتاع الأخطاء، وبعدها بيربط الـ
   endpoints.
2. **`Endpoints/ProductEndpoints.cs`** بيستقبل الطلب. الـ JSON body بيتحول على طول لـ
   `CreateProductCommand`. الـ endpoint مفيهوش أي منطق: بينادي
   `sender.Send(command, cancellationToken)` وخلاص.
3. **MediatR** بيلاقي الـ handler المناسب، وبيشغّل الـ pipeline قبله:
   - `LoggingBehavior` بيسجل اسم الأمر.
   - `ValidationBehavior` بيشغّل `CreateProductCommandValidator`.
4. لو التحقق فشل، بيترمي `ValidationException` والـ handler مش بيشتغل أصلًا. الـ
   middleware بيحولها لـ `400` مع أخطاء الحقول.
5. **`CreateProductCommandHandler`** بيعمل الشغل اللي محتاج داتابيز: الـ SKU لازم يكون
   مش مستخدم، والتصنيف لازم يكون موجود. بعدها بينادي `Product.Create(...)` اللي بيتحقق
   من باقي القواعد (السعر أكبر من صفر، المخزون مش سالب).
6. الـ handler بيضيف الكيان لجدول الكتابة، وبيطلب من `IProductProjectionWriter` ينسخه
   لجدول القراءة، وبعدها `SaveChangesAsync` **مرة واحدة**. الـ `SaveChanges` الواحدة =
   transaction واحدة، فالصفين بيتحفظوا مع بعض.
7. الـ handler بيرجع الـ `Guid` الجديد، والـ endpoint بيرد `201 Created`.

نقطة مهمة: الـ endpoint مش عارف حاجة عن EF ولا عن القواعد. لو بكرة قررت تغيّر طريقة
التخزين، الـ endpoint مش هيتغير.

---

## ٥. رحلة الاستعلام: `GET /api/products/{id}`

1. الـ endpoint بيبني `GetProductByIdQuery` ويبعته. نفس الـ pipeline، بس مفيش validator
   للاستعلامات، لأنها مش بتغيّر حاجة.
2. **`GetProductByIdQueryHandler`** بيعتمد على `IReadDbContext` مش `IWriteDbContext`. بيختار
   صف واحد من `ProductReadModels` ويحوله على طول لـ `ProductDetailsDto`. استعلام SQL واحد،
   من غير تحميل كيان، ومن غير تتبع.
3. لو رجع `null` معناه "مش موجود"، والـ endpoint بيحولها `404`.

---

## ٦. فين الفرق الحقيقي بين الناحيتين

لو CQRS كان أسماء فولدرات بس، كان ممكن تمسحه ومفيش حاجة تتغير. اللي بيختلف فعلًا:

1. **جدول مختلف.** `Products` للكتابة و `ProductReadModels` للقراءة. الـ
   `ReadDbContext` بيماب جداول القراءة بس، فالـ handler بتاع الاستعلام مش قادر يحمّل
   كيان `Product` حتى لو حب. الفصل مفروض بالـ compiler مش بتعليق في الكود.
2. **حقول مش موجودة في الكيان.** `ProductReadModel` فيه `CategoryName`، فقائمة المنتجات
   مش محتاجة join. وفيه كمان `StockStatus` (`InStock` / `LowStock` / `OutOfStock`) بيتحسب
   مرة واحدة وقت الكتابة، مش مع كل قراءة.
3. **شغل جانب الكتابة مش بيعمله أبدًا.** `GET /api/reports/inventory` بيعمل `GROUP BY`
   تصنيف ويجمع الكميات والقيمة **جوه SQL**. مفيش كيان تحمّله عشان تجيب الرقم ده، ومفيش
   أمر مقابل له.
4. **أشكال مختلفة لنفس البيانات.** القائمة بترجع `ProductListItemDto` والتفاصيل بترجع
   `ProductDetailsDto`. الشاشة بتطلب اللي محتاجاه بس.

**الحد الفاصل بين الناحيتين كلاس صغير واحد:** `ProductProjectionWriter`. في نظام كبير
الخطوة دي بتتم بشكل غير متزامن: الأمر بيكتب event، وعملية تانية بتقراه وتحدّث جدول
القراءة، فجانب القراءة بيتأخر لحظة. المشروع ده بيخليها متزامنة وجوه نفس الـ transaction
عشان تقدر تشغل عملية واحدة وتشوف الناحيتين منفصلتين. لو حبيت تحس بالفرق، الكلاس ده هو
الحاجة الوحيدة اللي هتستبدلها.

---

## ٧. ترتيب القراءة المقترح

1. `Domain/Products/Product.cs` — القواعد هنا. بص على `Create` و `AdjustStock`: مفيش
   setters عامة، فمستحيل تتخطى قاعدة.
2. `Application/Products/Commands/CreateProduct/` — التلات ملفات. ده القالب اللي كل أمر
   تاني بيتبعه.
3. `Application/Products/Queries/GetProducts/` — نسخة الاستعلام. قارنها بالأمر: مفيش
   `SaveChanges`، مفيش كيان، `Select` واحد لـ DTO.
4. `Application/Common/Behaviors/ValidationBehavior.cs` — إزاي التحقق بيشتغل من غير ما
   أي handler يطلبه.
5. `Application/Products/ReadModels/ProductReadModel.cs` — هنا CQRS بيبقى حقيقي مش أسماء
   فولدرات.
6. `Infrastructure/Write/ProductProjectionWriter.cs` — الكلاس الوحيد اللي يعرف الناحيتين.
7. `Infrastructure/Read/ReadDbContext.cs` — بص على قد إيه بيماب حاجات قليلة.
8. `Api/Endpoints/ProductEndpoints.cs` — قد إيه طبقة HTTP رفيعة.
9. `Api/Middleware/ExceptionHandlingMiddleware.cs` — إزاي الأخطاء بتبقى status codes.
10. `tests/CqrsDemo.Tests/Products/` — وبعدها اكتب اختبار زيادة بنفسك.

وانت شغّال، بص على الكونسول: `LoggingBehavior` بيطبع كل أمر وكل استعلام مع الوقت،
و`appsettings.Development.json` بيشغّل لوج SQL، فتقدر تشوف جمل `SELECT` و `INSERT` نفسها.

---

## ٨. أسئلة مقابلة بتتكرر على المشروع ده

**ليه استخدمت MediatR؟**
عشان الـ endpoint يبقى رفيع، وكل طلب يبقى ليه handler واحد واضح، وأقدر أحط سلوك مشترك
(تحقق، لوج، بعدين caching أو transactions) في مكان واحد من غير ما أكرره في كل handler.

**إيه الفرق بين Command و Query في الكود؟**
الأمر بيرجع `Guid` أو رقم أو `Unit`، وبيستخدم `IWriteDbContext` وبيحفظ. الاستعلام بيرجع
DTO، وبيستخدم `IReadDbContext` بس، ومش قادر يحفظ أصلًا.

**القراءة بتتأخر عن الكتابة؟**
في المشروع ده لأ، الاتنين في نفس الـ transaction. في نظام حقيقي أيوه، لأن التحديث بيمشي
عبر event، وده مقبول لو الشاشة بتتحمل التأخير البسيط. لو لازم تقرا اللي كتبته فورًا،
اقرا من جانب الكتابة في الحالة دي بس.

**إزاي بتمنع إن المخزون يبقى سالب؟**
القاعدة جوه الكيان (`AdjustStock`)، مش في الـ controller ولا في الـ validator. الـ
validator بيتحقق من الشكل (زي `delta` مش صفر)، أما القاعدة اللي بتعتمد على قيمة المخزون
الحالية فمكانها الكيان.

**ليه اختبارات على SQLite مش InMemory؟**
لأن استعلامات المشروع فيها `LIKE` و `GROUP BY`، ودي محتاجة provider حقيقي يترجمها.
الـ InMemory provider بيقبل استعلامات بتفشل على داتابيز حقيقية، فبيخدعك.

**إمتى مش المفروض تستخدم CQRS؟**
لما يكون عندك CRUD بسيط وشاشة واحدة بتقرا نفس شكل البيانات اللي بتتكتب. ساعتها هتضيف
تعقيد من غير مقابل. ابدأ بسيط، ولما القراءة تبقى هي المشكلة (استعلامات تقيلة، أشكال
مختلفة، أحجام كبيرة) افصلها.

---

## ٩. أخطاء شائعة تحاول تتجنبها

- تحط قواعد البيزنس في الـ controller أو في الـ validator.
- ترجع الكيان (entity) نفسه من الـ API، فتفتح الباب لتغييرات تكسر العقد.
- تنسى `AsNoTracking` في القراءة، فتخلي EF يتتبع صفوف مش هتتغير.
- تعمل استعلام وبعدها تعمل فلترة في الذاكرة بدل ما تحط الفلترة في SQL.
- تخلط بين الاتنين: handler استعلام بيحفظ، أو أمر بيرجع DTO كبير.

---

## ١٠. اللي متعمّد إنه مش موجود

عشان المشروع يفضل صغير ويبان منه الفكرة:

- **مصادقة وصلاحيات**: كل حاجة مفتوحة.
- **Migrations**: المشروع بيستخدم `EnsureCreated()` عشان `dotnet run` يشتغل من غير أي
  إعداد. المشروع الحقيقي بيستخدم `dotnet ef migrations add` و `dotnet ef database update`.
- **تحديث جدول القراءة بشكل غير متزامن** (outbox / message bus).
- **داتابيز حقيقية**: SQLite مش بيقدر يعمل `SUM` على عمود `decimal`، وعشان كده
  `GetInventorySummaryQueryHandler` بيحوّل لـ `double`. على SQL Server أو PostgreSQL
  هتجمع الـ decimal مباشرة.
- **Event sourcing**: نمط تاني بيتذكر جنب CQRS، مش محتاجه عشان تفهم CQRS، وأصعب بكتير.

---

## ١١. على ويندوز

- نزّل `.NET 8 SDK`، وبعدها `dotnet --version` هيشتغل في PowerShell، و Visual Studio 2022
  هيفتح `CqrsDemo.sln` على طول.
- `dotnet run --project src\CqrsDemo.Api` بيشغّل الـ API على `http://localhost:5080`.
- ملف الداتابيز بيظهر في `src\CqrsDemo.Api\cqrs-demo.db`. افتحه بـ DB Browser for SQLite
  وهتشوف أربع جداول: `Products` و `Categories` (الكتابة)، و `ProductReadModels` و
  `CategoryReadModels` (القراءة). غيّر منتج من Swagger، اعمل refresh، وشوف صف القراءة
  بيتغير.
- لو البورت 5080 مشغول، شغّله على بورت تاني:

```
dotnet run --project src\CqrsDemo.Api --urls http://localhost:5099
```
