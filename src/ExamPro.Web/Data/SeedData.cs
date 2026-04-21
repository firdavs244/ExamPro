using ExamPro.Web.Models.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ExamPro.Web.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        // Roles
        foreach (var r in new[] { "Admin", "Teacher", "Student" })
            if (!await roles.RoleExistsAsync(r))
                await roles.CreateAsync(new IdentityRole<Guid>(r));

        // Users
        async Task<ApplicationUser> EnsureUser(string email, string firstName, string lastName, string password, string role)
        {
            var u = await users.FindByEmailAsync(email);
            if (u != null) return u;
            u = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                DateOfBirth = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                IsActive = true
            };
            var res = await users.CreateAsync(u, password);
            if (!res.Succeeded) throw new Exception(string.Join("; ", res.Errors.Select(e => e.Description)));
            await users.AddToRoleAsync(u, role);
            return u;
        }

        var admin = await EnsureUser("admin@exampro.uz", "System", "Admin", "Admin@123456", "Admin");
        var teacher = await EnsureUser("teacher@exampro.uz", "John", "Teacher", "Teacher@123", "Teacher");
        var s1 = await EnsureUser("ali@exampro.uz", "Ali", "Karimov", "Student@123", "Student");
        var s2 = await EnsureUser("madina@exampro.uz", "Madina", "Rasulova", "Student@123", "Student");
        var s3 = await EnsureUser("bobur@exampro.uz", "Bobur", "Nazarov", "Student@123", "Student");
        var s4 = await EnsureUser("zarina@exampro.uz", "Zarina", "Kamalova", "Student@123", "Student");
        var s5 = await EnsureUser("javokhir@exampro.uz", "Javokhir", "Tojiddinov", "Student@123", "Student");

        if (await db.Categories.AnyAsync()) return; // questions/exams already seeded

        // Categories
        var cats = new List<Category>
        {
            new() { Name = "Programming",      Description = "Software development and coding",  IconClass = "fas fa-code",         Color = "#6366f1" },
            new() { Name = "Mathematics",      Description = "Numbers, algebra, geometry",       IconClass = "fas fa-square-root-alt", Color = "#06b6d4" },
            new() { Name = "General Knowledge",Description = "Trivia and general topics",        IconClass = "fas fa-globe",        Color = "#10b981" },
            new() { Name = "History",          Description = "World and regional history",       IconClass = "fas fa-landmark",     Color = "#f59e0b" },
            new() { Name = "Computer Science", Description = "Algorithms, data structures, OS",  IconClass = "fas fa-microchip",    Color = "#8b5cf6" },
            new() { Name = "English",          Description = "Grammar, vocabulary, comprehension", IconClass = "fas fa-language",  Color = "#ec4899" },
            new() { Name = "Geography",        Description = "Countries, capitals, landforms",   IconClass = "fas fa-map",          Color = "#3b82f6" },
            new() { Name = "Physics",          Description = "Mechanics, electricity, optics",   IconClass = "fas fa-atom",         Color = "#ef4444" },
        };
        db.Categories.AddRange(cats);
        await db.SaveChangesAsync();

        Category C(string name) => cats.First(c => c.Name == name);

        // ---- Question helpers
        Question MC(string text, string[] opts, int correctIdx, string? expl = null, int pts = 1) => new()
        {
            Text = text,
            QuestionType = QuestionType.SingleChoice,
            Points = pts,
            Explanation = expl,
            Answers = opts.Select((o, i) => new Answer { Text = o, IsCorrect = i == correctIdx, OrderIndex = i }).ToList()
        };
        Question TF(string text, bool answer, string? expl = null) => new()
        {
            Text = text,
            QuestionType = QuestionType.TrueFalse,
            Points = 1,
            Explanation = expl,
            Answers = new List<Answer>
            {
                new() { Text = "True",  IsCorrect = answer,  OrderIndex = 0 },
                new() { Text = "False", IsCorrect = !answer, OrderIndex = 1 }
            }
        };

        // ===== Exams + Questions
        var examData = new List<(string title, string desc, Category cat, int dur, int pass, List<Question> qs)>
        {
            ("C# Fundamentals", "Variables, types, OOP, LINQ basics in C#.", C("Programming"), 25, 60, new List<Question>
            {
                MC("Which keyword declares a constant in C#?", new[]{"const","static","readonly","final"}, 0, "const fields are compile-time constants."),
                MC("Default access modifier for class members in C#?", new[]{"public","private","protected","internal"}, 1),
                MC("Which type is a reference type?", new[]{"int","double","struct","string"}, 3, "string is a reference type backed by an immutable char array."),
                MC("Which loop is guaranteed to execute at least once?", new[]{"for","while","do-while","foreach"}, 2),
                MC("What does LINQ stand for?", new[]{"Language Integrated Query","Linked Query","Linear Query","List Index Query"}, 0),
                MC("Which keyword inherits from a base class?", new[]{":","extends","implements","inherits"}, 0),
                MC("Which collection allows duplicates and ordered access?", new[]{"HashSet<T>","List<T>","Dictionary<K,V>","Queue<T>"}, 1),
                MC("Output of: Console.WriteLine(typeof(int).Name);", new[]{"Int32","int","Integer","System.Int"}, 0),
                MC("Which is the correct null-conditional operator?", new[]{"??","?.","?:","!."}, 1),
                MC("Async methods return what most commonly?", new[]{"void","Task","Action","Func"}, 1, "Task or Task<T> for awaitable methods."),
                MC("Which keyword exits a loop immediately?", new[]{"break","continue","return","exit"}, 0),
                MC("Which collection is key-based and unordered?", new[]{"List<T>","Dictionary<K,V>","Stack<T>","Array"}, 1),
                MC("`var x = 5;` — what type is x?", new[]{"object","dynamic","int","long"}, 2),
                MC("Which is NOT an OOP pillar?", new[]{"Encapsulation","Inheritance","Compilation","Polymorphism"}, 2),
                MC("What does `using` block do for IDisposable?", new[]{"Calls Dispose()","Closes file","Throws","Nothing"}, 0),
                MC("How to declare an extension method?", new[]{"static method with `this` first param","Inherit","Override","Partial"}, 0),
                MC("Which is the correct way to throw a new exception?", new[]{"raise new Ex();","throw new Ex();","new throw Ex;","emit Ex;"}, 1),
                MC("`==` for strings in C# compares?", new[]{"References","Hash","Content","Length"}, 2, "string overrides == to compare values."),
                TF("Structs in C# are value types.", true),
                TF("`int` is an alias for System.Int64.", false, "int is System.Int32."),
            }),

            ("Mathematics Basics", "Arithmetic, algebra, fractions, percentages.", C("Mathematics"), 25, 60, new List<Question>
            {
                MC("12 + 7 × 3 = ?", new[]{"57","33","30","51"}, 1, "Multiplication first: 7×3=21; 12+21=33."),
                MC("Square root of 144?", new[]{"10","11","12","14"}, 2),
                MC("25% of 200 = ?", new[]{"25","40","50","75"}, 2),
                MC("Solve: 2x + 6 = 14, x = ?", new[]{"2","3","4","6"}, 2),
                MC("1/2 + 1/3 = ?", new[]{"2/5","5/6","3/5","1/6"}, 1),
                MC("Area of a rectangle 8×5?", new[]{"13","26","40","45"}, 2),
                MC("Perimeter of a square with side 7?", new[]{"14","21","28","49"}, 2),
                MC("If 3x = 27, x = ?", new[]{"3","6","9","12"}, 2),
                MC("0.25 as a fraction?", new[]{"1/2","1/3","1/4","1/5"}, 2),
                MC("How many degrees in a triangle?", new[]{"90","180","270","360"}, 1),
                MC("Next in sequence: 2, 4, 8, 16, ?", new[]{"24","30","32","36"}, 2),
                MC("LCM of 4 and 6?", new[]{"10","12","18","24"}, 1),
                MC("GCD of 18 and 24?", new[]{"3","6","9","12"}, 1),
                MC("Solve: x² = 49, x = ?", new[]{"6","7","±7","±8"}, 2),
                MC("If a=3, b=4, then a²+b² = ?", new[]{"7","12","25","49"}, 2),
                MC("Simplify: 3(x+2) = ?", new[]{"3x+2","3x+6","x+6","3x+5"}, 1),
                MC("How many minutes in 2.5 hours?", new[]{"125","150","160","180"}, 1),
                MC("If a circle has radius 7, area ≈ ?", new[]{"22","49","154","308"}, 2, "πr² ≈ 22/7 × 49 = 154."),
                MC("10! / 8! = ?", new[]{"10","45","90","100"}, 2, "10×9 = 90."),
                MC("If 5 workers build a wall in 6 days, how long for 10 workers?", new[]{"2","3","4","5"}, 1),
                TF("Every prime number is odd.", false, "2 is prime and even."),
                TF("0 is an even number.", true),
                MC("log₁₀(100) = ?", new[]{"1","2","10","100"}, 1),
                MC("sin(90°) = ?", new[]{"0","0.5","1","√2"}, 2),
                MC("How many edges does a cube have?", new[]{"6","8","10","12"}, 3),
            }),

            ("General Knowledge", "Trivia covering science, art, and society.", C("General Knowledge"), 15, 60, new List<Question>
            {
                MC("Largest planet in the solar system?", new[]{"Earth","Mars","Jupiter","Saturn"}, 2),
                MC("Who painted the Mona Lisa?", new[]{"Van Gogh","Picasso","Leonardo da Vinci","Michelangelo"}, 2),
                MC("Chemical symbol for gold?", new[]{"Go","Gd","Au","Ag"}, 2, "Au from Latin 'aurum'."),
                MC("Which language has the most native speakers?", new[]{"English","Mandarin Chinese","Spanish","Hindi"}, 1),
                MC("Smallest country in the world?", new[]{"Monaco","Vatican City","San Marino","Liechtenstein"}, 1),
                MC("How many continents are there?", new[]{"5","6","7","8"}, 2),
                MC("Speed of light (km/s) ≈ ?", new[]{"30,000","300,000","3,000,000","3,000"}, 1),
                MC("Tallest mountain in the world?", new[]{"K2","Kangchenjunga","Mount Everest","Lhotse"}, 2),
                MC("Currency of Japan?", new[]{"Yuan","Won","Yen","Ringgit"}, 2),
                MC("Who wrote 'Hamlet'?", new[]{"Dickens","Shakespeare","Tolstoy","Chaucer"}, 1),
                MC("Largest ocean?", new[]{"Atlantic","Indian","Arctic","Pacific"}, 3),
                MC("What gas do plants absorb?", new[]{"Oxygen","Carbon dioxide","Nitrogen","Helium"}, 1),
                MC("Hardest natural substance?", new[]{"Iron","Quartz","Diamond","Steel"}, 2),
                MC("Who developed the theory of relativity?", new[]{"Newton","Einstein","Darwin","Tesla"}, 1),
                MC("Currency of Uzbekistan?", new[]{"Som","Tenge","Manat","Ruble"}, 0),
            }),

            ("World History", "Major events from antiquity to the 20th century.", C("History"), 25, 60, new List<Question>
            {
                MC("Year WWII ended?", new[]{"1943","1944","1945","1946"}, 2),
                MC("Who was the first US president?", new[]{"Adams","Jefferson","Washington","Lincoln"}, 2),
                MC("Ancient civilization that built the pyramids of Giza?", new[]{"Mayan","Roman","Egyptian","Greek"}, 2),
                MC("French Revolution began in?", new[]{"1689","1789","1815","1848"}, 1),
                MC("Who was the conqueror known as Amir Temur (Tamerlane)?", new[]{"Mongol khan","Turkic-Mongol founder of Timurid Empire","Ottoman sultan","Persian shah"}, 1),
                MC("Year of Soviet Union dissolution?", new[]{"1989","1990","1991","1993"}, 2),
                MC("Berlin Wall fell in?", new[]{"1985","1987","1989","1991"}, 2),
                MC("Who wrote 'Communist Manifesto'?", new[]{"Lenin","Marx & Engels","Stalin","Trotsky"}, 1),
                MC("First moon landing year?", new[]{"1965","1969","1971","1975"}, 1),
                MC("Roman Empire fell (West) in?", new[]{"376","476","576","676"}, 1),
                MC("Christopher Columbus reached the Americas in?", new[]{"1392","1492","1592","1692"}, 1),
                MC("Magna Carta signed in?", new[]{"1066","1215","1453","1492"}, 1),
                MC("Hiroshima bombing year?", new[]{"1942","1944","1945","1947"}, 2),
                MC("Founder of the Mongol Empire?", new[]{"Kublai Khan","Genghis Khan","Ögedei Khan","Batu Khan"}, 1),
                MC("Year Uzbekistan declared independence?", new[]{"1989","1990","1991","1992"}, 2),
                MC("Who was the last tsar of Russia?", new[]{"Alexander III","Nicholas II","Peter II","Paul I"}, 1),
                MC("Cold War mainly between?", new[]{"USA & UK","USA & USSR","USSR & China","UK & France"}, 1),
                MC("Renaissance began in which country?", new[]{"France","Italy","Germany","Spain"}, 1),
                MC("Battle of Waterloo year?", new[]{"1805","1815","1821","1830"}, 1),
                MC("Who unified Germany in 1871?", new[]{"Bismarck","Hitler","Wilhelm II","Frederick"}, 0),
            }),

            ("Computer Science Fundamentals", "Algorithms, data structures, OS basics.", C("Computer Science"), 30, 70, new List<Question>
            {
                MC("Big-O of binary search?", new[]{"O(1)","O(log n)","O(n)","O(n log n)"}, 1),
                MC("Worst-case complexity of Quick Sort?", new[]{"O(n)","O(n log n)","O(n²)","O(log n)"}, 2),
                MC("Stack follows which order?", new[]{"FIFO","LIFO","Random","Priority"}, 1),
                MC("Queue follows which order?", new[]{"FIFO","LIFO","Random","Priority"}, 0),
                MC("Which data structure uses key-value pairs?", new[]{"Array","List","Hash Table","Tree"}, 2),
                MC("HTTP default port?", new[]{"21","25","80","443"}, 2),
                MC("HTTPS default port?", new[]{"80","443","8080","21"}, 1),
                MC("RAM is what kind of memory?", new[]{"Volatile","Non-volatile","Read-only","Sequential"}, 0),
                MC("Which of these is NOT an OS?", new[]{"Linux","Windows","Oracle","macOS"}, 2),
                MC("Process vs thread: threads share?", new[]{"PID","Memory address space","File descriptors only","Nothing"}, 1),
                MC("Which sort is stable?", new[]{"Quick Sort","Heap Sort","Merge Sort","Selection Sort"}, 2),
                MC("Time complexity of accessing array element by index?", new[]{"O(1)","O(log n)","O(n)","O(n²)"}, 0),
                MC("TCP is at which OSI layer?", new[]{"Network","Transport","Session","Application"}, 1),
                MC("DNS converts?", new[]{"IP→MAC","Domain→IP","URL→Path","HTTP→HTTPS"}, 1),
                MC("RAID 1 provides?", new[]{"Striping","Mirroring","Parity","Compression"}, 1),
                MC("Which is a NoSQL database?", new[]{"PostgreSQL","MySQL","MongoDB","Oracle"}, 2),
                MC("Git command to start a new repo?", new[]{"git start","git init","git new","git create"}, 1),
                MC("Which is NOT a programming paradigm?", new[]{"OOP","Functional","Procedural","Recursive"}, 3),
                MC("Heap is used for?", new[]{"Static memory","Dynamic memory allocation","Function calls","Code"}, 1),
                MC("Which is single inheritance only?", new[]{"C++","Java","Python","Perl"}, 1),
            }),

            ("English Grammar", "Tenses, articles, prepositions, vocabulary.", C("English"), 20, 60, new List<Question>
            {
                MC("Choose: She ___ to school every day.", new[]{"go","goes","going","gone"}, 1),
                MC("Past tense of 'run'?", new[]{"runned","ran","run","running"}, 1),
                MC("Past participle of 'write'?", new[]{"wrote","writed","written","writing"}, 2),
                MC("Choose: I have lived here ___ 2010.", new[]{"for","since","from","at"}, 1),
                MC("Plural of 'child'?", new[]{"childs","childes","children","childrens"}, 2),
                MC("Article: ___ apple a day keeps the doctor away.", new[]{"A","An","The","No article"}, 1),
                MC("Choose: He is interested ___ music.", new[]{"on","at","in","of"}, 2),
                MC("Synonym of 'happy'?", new[]{"sad","angry","joyful","tired"}, 2),
                MC("Antonym of 'expensive'?", new[]{"cheap","costly","valuable","precious"}, 0),
                MC("Choose: If I ___ rich, I would travel.", new[]{"am","was","were","be"}, 2, "Second conditional uses 'were'."),
                MC("Comparative of 'good'?", new[]{"gooder","better","best","more good"}, 1),
                MC("Superlative of 'bad'?", new[]{"baddest","worse","worst","more bad"}, 2),
                MC("Choose: She speaks English ___ than I do.", new[]{"good","better","best","well"}, 1),
                MC("Identify the verb: 'The cat sleeps.'", new[]{"The","cat","sleeps","none"}, 2),
                MC("Choose tense: 'I am eating.'", new[]{"Past","Present simple","Present continuous","Future"}, 2),
                MC("Choose: Neither he ___ his friends were there.", new[]{"nor","or","and","but"}, 0),
                MC("Plural of 'mouse' (animal)?", new[]{"mouses","mice","mouse","mices"}, 1),
                MC("Reported speech: He said, 'I am tired.' → He said he ___ tired.", new[]{"is","was","were","had been"}, 1),
                MC("Choose: There ___ a lot of people.", new[]{"is","are","was","be"}, 1),
                MC("Choose passive: 'They built the house.' → 'The house ___ by them.'", new[]{"is built","was built","built","were built"}, 1),
            }),

            ("World Geography", "Countries, capitals, rivers, mountains.", C("Geography"), 20, 60, new List<Question>
            {
                MC("Capital of Australia?", new[]{"Sydney","Melbourne","Canberra","Perth"}, 2),
                MC("Capital of Canada?", new[]{"Toronto","Ottawa","Montreal","Vancouver"}, 1),
                MC("Capital of Uzbekistan?", new[]{"Samarkand","Bukhara","Tashkent","Khiva"}, 2),
                MC("Longest river in the world?", new[]{"Amazon","Nile","Yangtze","Mississippi"}, 1),
                MC("Largest desert?", new[]{"Sahara","Gobi","Antarctic","Kalahari"}, 2, "Antarctic Desert is the largest by area."),
                MC("Country with most population?", new[]{"USA","India","China","Indonesia"}, 1),
                MC("Capital of Brazil?", new[]{"Rio","São Paulo","Brasília","Salvador"}, 2),
                MC("Mt. Everest is in which range?", new[]{"Andes","Alps","Himalayas","Rockies"}, 2),
                MC("Country shaped like a boot?", new[]{"Spain","Italy","Greece","Portugal"}, 1),
                MC("Largest country by area?", new[]{"Canada","USA","China","Russia"}, 3),
                MC("Capital of Egypt?", new[]{"Cairo","Alexandria","Luxor","Giza"}, 0),
                MC("Continent of Egypt?", new[]{"Asia","Africa","Europe","Oceania"}, 1),
                MC("River through Paris?", new[]{"Thames","Seine","Danube","Rhine"}, 1),
                MC("Capital of South Korea?", new[]{"Pyongyang","Tokyo","Seoul","Beijing"}, 2),
                MC("Aral Sea is between?", new[]{"Kazakhstan & Uzbekistan","Russia & China","Turkey & Iran","India & Pakistan"}, 0),
                MC("Highest waterfall?", new[]{"Niagara","Victoria","Angel Falls","Iguazu"}, 2),
                MC("Capital of Germany?", new[]{"Munich","Hamburg","Berlin","Frankfurt"}, 2),
                MC("Equator passes through which country?", new[]{"Mexico","Brazil","Argentina","South Africa"}, 1),
                MC("Capital of Turkey?", new[]{"Istanbul","Ankara","Izmir","Bursa"}, 1),
                MC("Largest island?", new[]{"Borneo","Madagascar","Greenland","New Guinea"}, 2),
            }),

            ("Physics Basics", "Mechanics, energy, electricity, optics.", C("Physics"), 25, 65, new List<Question>
            {
                MC("Unit of force?", new[]{"Joule","Newton","Watt","Pascal"}, 1),
                MC("Acceleration due to gravity (Earth) ≈ ?", new[]{"9.8 m/s²","8.9 m/s²","10.5 m/s²","11.2 m/s²"}, 0),
                MC("Speed of light ≈ ?", new[]{"3×10⁸ m/s","3×10⁶ m/s","3×10¹⁰ m/s","3×10⁵ m/s"}, 0),
                MC("Unit of electric current?", new[]{"Volt","Ohm","Ampere","Coulomb"}, 2),
                MC("Ohm's law: V = ?", new[]{"IR","I/R","R/I","I+R"}, 0),
                MC("Energy unit?", new[]{"Newton","Joule","Watt","Pascal"}, 1),
                MC("Power = ?", new[]{"Force × distance","Work / time","Mass × velocity","Force / area"}, 1),
                MC("First law of motion is also called?", new[]{"Inertia","Action-reaction","Acceleration","Gravity"}, 0),
                MC("Light travels fastest in?", new[]{"Water","Glass","Vacuum","Air"}, 2),
                MC("Sound cannot travel through?", new[]{"Air","Water","Solids","Vacuum"}, 3),
                MC("Pressure unit?", new[]{"Pascal","Newton","Joule","Watt"}, 0),
                MC("Color of light with longest wavelength?", new[]{"Violet","Green","Yellow","Red"}, 3),
                MC("Echo is caused by?", new[]{"Refraction","Reflection of sound","Diffraction","Absorption"}, 1),
                MC("Mass × velocity = ?", new[]{"Force","Momentum","Energy","Pressure"}, 1),
                MC("Boiling point of water at sea level?", new[]{"50°C","75°C","100°C","120°C"}, 2),
                MC("Si unit of frequency?", new[]{"Hertz","Joule","Pascal","Tesla"}, 0),
                MC("Newton's 3rd law: every action has?", new[]{"None","Equal & opposite reaction","Greater reaction","Smaller reaction"}, 1),
                MC("Density formula?", new[]{"m × v","m / v","v / m","m + v"}, 1),
                MC("Magnetic field unit?", new[]{"Tesla","Ohm","Ampere","Volt"}, 0),
                MC("Lens that converges light?", new[]{"Concave","Convex","Plane","Cylindrical"}, 1),
            }),

            ("ASP.NET Core MVC", "Web development with .NET 9, MVC, EF Core.", C("Programming"), 30, 70, new List<Question>
            {
                MC("MVC stands for?", new[]{"Model-View-Controller","Multi-Version Container","Module-View-Class","My-View-Component"}, 0),
                MC("Default port for `dotnet run` (HTTPS)?", new[]{"5000","5001","8080","443"}, 1),
                MC("Which file configures middleware in modern ASP.NET Core?", new[]{"Startup.cs","Program.cs","appsettings.json","Web.config"}, 1, ".NET 6+ uses minimal hosting model in Program.cs."),
                MC("Routing attribute for HTTP GET?", new[]{"[Get]","[HttpGet]","[Route]","[Action]"}, 1),
                MC("Dependency Injection lifetime that is per-request?", new[]{"Singleton","Transient","Scoped","Per-call"}, 2),
                MC("Razor file extension?", new[]{".html",".cshtml",".aspx",".razor"}, 1),
                MC("Which package brings EF Core for PostgreSQL?", new[]{"Microsoft.EFCore","Npgsql.EntityFrameworkCore.PostgreSQL","Pomelo.EFCore","Oracle.EFCore"}, 1),
                MC("EF Core: which method saves changes?", new[]{"Commit()","SaveChanges()","Persist()","Apply()"}, 1),
                MC("`[Authorize]` attribute requires?", new[]{"Identity to be configured","Nothing","HTTPS only","Custom middleware"}, 0),
                MC("AntiForgeryToken protects against?", new[]{"XSS","CSRF","SQL Injection","DDoS"}, 1),
                MC("SignalR is used for?", new[]{"Job scheduling","Real-time bidirectional comms","Static files","Logging"}, 1),
                MC("ViewBag is what type?", new[]{"static","dynamic","object","string"}, 1),
                MC("Tag helper for forms?", new[]{"asp-action","html-action","mvc-action","route-action"}, 0),
                MC("Which method registers MVC services?", new[]{"AddMvc()","UseMvc()","AddControllersWithViews()","UseControllers()"}, 2),
                MC("Static files are served via?", new[]{"app.UseStaticFiles()","app.UseRouting()","app.UseHttpsRedirection()","app.UseStatic()"}, 0),
                MC("DbContext is registered as?", new[]{"Singleton","Transient","Scoped","Captured"}, 2),
                MC("`ModelState.IsValid` returns true when?", new[]{"Always","Validation passed","DB connected","Form posted"}, 1),
                MC("Health checks endpoint default path?", new[]{"/status","/health","/ping","/check"}, 1),
                MC("Which logger is built-in?", new[]{"Serilog","NLog","Microsoft.Extensions.Logging","Log4Net"}, 2),
                MC("Configuration uses which pattern?", new[]{"Singleton","Options pattern","Factory","Visitor"}, 1),
                MC("Cookies authentication scheme name (default)?", new[]{"Identity.Application","Cookies","Bearer","JWT"}, 0),
                MC("Which is NOT a return type of an action?", new[]{"IActionResult","ActionResult<T>","ViewResult","BlobResult"}, 3),
                MC("Razor expression starts with?", new[]{"<%","@@","%@","#"}, 1),
                MC("Which middleware order is correct?", new[]{"Routing → Auth → Endpoints","Auth → Routing → Endpoints","Endpoints → Routing → Auth","Routing → Endpoints → Auth"}, 0),
                TF("In .NET 9, controllers must inherit from `Controller` to return Views.", true),
            }),

            ("Docker & DevOps", "Containers, images, compose, CI/CD basics.", C("Computer Science"), 20, 60, new List<Question>
            {
                MC("Docker images are built from?", new[]{"Containerfile","Dockerfile","Imagefile","Buildfile"}, 1),
                MC("Command to list running containers?", new[]{"docker ls","docker ps","docker list","docker show"}, 1),
                MC("Which command runs a new container?", new[]{"docker exec","docker run","docker start","docker launch"}, 1),
                MC("Docker Compose default file name?", new[]{"compose.yml","docker.yml","docker-compose.yml","stack.yml"}, 2),
                MC("Mounting a host folder is called?", new[]{"Bind mount","Volume mount","Tmpfs","Snapshot"}, 0),
                MC("Which port mapping syntax is correct?", new[]{"host:container","container:host","random:host","host>container"}, 0),
                MC("Best practice for image size?", new[]{"Use Ubuntu base","Use Alpine base","Always copy /","Install all tools"}, 1),
                MC("Multi-stage builds are used to?", new[]{"Make pretty Dockerfiles","Reduce final image size","Skip layers","Build faster"}, 1),
                MC("`docker exec -it` does what?", new[]{"Stops a container","Runs a command interactively in container","Builds image","Tags image"}, 1),
                MC("CI/CD stands for?", new[]{"Code Inspection / Code Delivery","Continuous Integration / Continuous Delivery","Container Image / Container Deploy","Code Improve / Code Deploy"}, 1),
                MC("Which is NOT a CI tool?", new[]{"GitHub Actions","Jenkins","GitLab CI","PostgreSQL"}, 3),
                MC("Where do containers store ephemeral data?", new[]{"Volume","Image","Container layer (writable)","Host /etc"}, 2),
                MC("Default container restart policy?", new[]{"always","on-failure","no","unless-stopped"}, 2),
                MC("Which command shows container logs?", new[]{"docker logs","docker out","docker print","docker tail"}, 0),
                MC("`HEALTHCHECK` in Dockerfile checks?", new[]{"Build status","Container responsiveness","Image vulnerabilities","Network latency"}, 1),
            }),
        };

        // Insert exams
        foreach (var (title, desc, cat, dur, pass, qs) in examData)
        {
            for (int i = 0; i < qs.Count; i++) qs[i].OrderIndex = i;
            var exam = new Exam
            {
                Title = title,
                Description = desc,
                CategoryId = cat.Id,
                CreatedByUserId = teacher.Id,
                DurationMinutes = dur,
                PassingScore = pass,
                TotalQuestions = qs.Count,
                AllowedAttempts = 3,
                Questions = qs
            };
            db.Exams.Add(exam);
        }
        await db.SaveChangesAsync();

        // Sample completed sessions for analytics
        var rnd = new Random(42);
        var students = new[] { s1, s2, s3, s4, s5 };
        var examsList = await db.Exams.Include(e => e.Questions).ToListAsync();
        foreach (var stu in students)
        {
            foreach (var ex in examsList.Take(3))
            {
                var session = new ExamSession
                {
                    ExamId = ex.Id,
                    UserId = stu.Id,
                    StartedAt = DateTime.UtcNow.AddDays(-rnd.Next(1, 28)).AddHours(-rnd.Next(0, 5)),
                    Status = ExamSessionStatus.Completed,
                };
                session.FinishedAt = session.StartedAt.AddMinutes(rnd.Next(8, ex.DurationMinutes));
                var correct = rnd.Next(ex.Questions.Count / 3, ex.Questions.Count);
                var pct = (decimal)correct / ex.Questions.Count * 100m;
                var totalPts = ex.Questions.Sum(q => q.Points);
                var score = (decimal)Math.Round((double)pct * totalPts / 100.0, 2);
                session.Result = new ExamResult
                {
                    UserId = stu.Id,
                    ExamId = ex.Id,
                    Score = score,
                    TotalQuestions = ex.Questions.Count,
                    Percentage = Math.Round(pct, 2),
                    CorrectAnswers = correct,
                    WrongAnswers = ex.Questions.Count - correct,
                    SkippedAnswers = 0,
                    TimeTakenSeconds = (int)(session.FinishedAt!.Value - session.StartedAt).TotalSeconds,
                    IsPassed = pct >= ex.PassingScore,
                    CompletedAt = session.FinishedAt!.Value
                };
                db.ExamSessions.Add(session);
            }
        }
        await db.SaveChangesAsync();
    }
}
