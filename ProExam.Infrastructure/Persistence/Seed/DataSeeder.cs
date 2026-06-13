using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;
using ProExam.Domain.Enums;
using ProExam.Infrastructure.Persistence;

namespace ProExam.Infrastructure.Persistence.Seed;

public static class DataSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        if (await context.Users.AnyAsync())
            return;

        var now = DateTimeOffset.UtcNow;

        // ── Users ──────────────────────────────────────────────
        var adminUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "admin@proexam.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin1234!"),
            FirstName = "System",
            LastName = "Admin",
            RoleId = (int)UserRole.Admin,
            AccountStatus = AccountStatus.Active,
            CreatedAt = now
        };

        var expertUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "expert@proexam.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Expert1234!"),
            FirstName = "Sarah",
            LastName = "Ahmed",
            RoleId = (int)UserRole.Expert,
            AccountStatus = AccountStatus.Active,
            CreatedAt = now
        };

        var candidateUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "kgharaybehdev@gmail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Test1234!"),
            FirstName = "Karam",
            LastName = "Gharaybeh",
            RoleId = (int)UserRole.Candidate,
            AccountStatus = AccountStatus.Active,
            CreatedAt = now
        };

        context.Users.AddRange(adminUser, expertUser, candidateUser);
        await context.SaveChangesAsync();

        // ── Expert & Candidate profiles ────────────────────────
        var expert = new Expert
        {
            Id = Guid.NewGuid(),
            UserId = expertUser.Id,
            ExpertiseAreas = "Medical-Surgical Nursing, Critical Care, Pharmacology",
            Qualifications = "PhD in Nursing Education, RN, 15 years clinical experience",
            IsVerified = true,
            CreatedAt = now
        };

        var candidate = new Candidate
        {
            Id = Guid.NewGuid(),
            UserId = candidateUser.Id,
            Specialization = "General Nursing",
            CertificationTarget = "QCHP Registered Nurse",
            Country = "Qatar",
            CreatedAt = now
        };

        context.Experts.Add(expert);
        context.Candidates.Add(candidate);
        await context.SaveChangesAsync();

        // ── Test Banks ─────────────────────────────────────────
        var tb1 = new TestBank
        {
            Id = Guid.NewGuid(),
            Name = "QCHP Registered Nurse Exam Prep",
            Country = "Qatar",
            CertificationType = "QCHP - RN",
            Description = "Comprehensive preparation for the Qatar Council for Healthcare Practitioners (QCHP) Registered Nurse licensing exam. Covers medical-surgical nursing, pharmacology, and patient safety.",
            CreatedBy = expertUser.Id,
            CreatedAt = now
        };

        var tb2 = new TestBank
        {
            Id = Guid.NewGuid(),
            Name = "DHA/HAAD Nursing License Exam",
            Country = "UAE",
            CertificationType = "DHA - RN",
            Description = "Complete question bank for the Dubai Health Authority (DHA) and Health Authority Abu Dhabi (HAAD) nursing license examinations. Focuses on evidence-based practice and UAE healthcare standards.",
            CreatedBy = expertUser.Id,
            CreatedAt = now
        };

        var tb3 = new TestBank
        {
            Id = Guid.NewGuid(),
            Name = "NCLEX-RN Practice Questions",
            Country = "International",
            CertificationType = "NCLEX-RN",
            Description = "Extensive NCLEX-RN practice covering all eight client needs categories: safe and effective care environment, health promotion, psychosocial integrity, and physiological integrity.",
            CreatedBy = expertUser.Id,
            CreatedAt = now
        };

        context.TestBanks.AddRange(tb1, tb2, tb3);
        await context.SaveChangesAsync();

        // ── Topics ─────────────────────────────────────────────
        var topics = new List<Topic>
        {
            new() { Id = Guid.NewGuid(), TestBankId = tb1.Id, Name = "Medical-Surgical Nursing", Description = "Adult health, perioperative care, and chronic disease management", TotalQuestions = 4 },
            new() { Id = Guid.NewGuid(), TestBankId = tb1.Id, Name = "Pharmacology", Description = "Drug classifications, calculations, and administration", TotalQuestions = 3 },
            new() { Id = Guid.NewGuid(), TestBankId = tb2.Id, Name = "Maternal & Child Health", Description = "Prenatal care, labor & delivery, and pediatric nursing", TotalQuestions = 3 },
            new() { Id = Guid.NewGuid(), TestBankId = tb2.Id, Name = "Mental Health Nursing", Description = "Psychiatric disorders, therapeutic communication, and crisis intervention", TotalQuestions = 3 },
            new() { Id = Guid.NewGuid(), TestBankId = tb3.Id, Name = "Safe & Effective Care Environment", Description = "Management of care, safety, infection control, and quality improvement", TotalQuestions = 3 },
            new() { Id = Guid.NewGuid(), TestBankId = tb3.Id, Name = "Physiological Integrity", Description = "Basic care, pharmacological therapies, reduction of risk potential", TotalQuestions = 3 },
        };

        context.Topics.AddRange(topics);
        await context.SaveChangesAsync();

        var t1 = topics[0]; var t2 = topics[1]; var t3 = topics[2];
        var t4 = topics[3]; var t5 = topics[4]; var t6 = topics[5];

        // ── Questions ───────────────────────────────────────────
        var questions = new List<Question>();

        // --- TB1 / Topic 1: Medical-Surgical Nursing ---
        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t1.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A 55-year-old male patient is admitted with chest pain radiating to the left arm, diaphoresis, and shortness of breath. An ECG shows ST-segment elevation in leads V1–V4. Which priority nursing intervention should the nurse initiate first?</p><ol type=""A""><li>Administer sublingual nitroglycerin</li><li>Draw cardiac enzymes</li><li>Prepare the patient for emergent percutaneous coronary intervention</li><li>Apply supplemental oxygen at 2 L/min via nasal cannula</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "A",
            Explanation = "The priority intervention for a suspected myocardial infarction with ST-segment elevation is administering nitroglycerin to relieve chest pain and reduce myocardial oxygen demand. Oxygen and cardiac enzymes are important but secondary to pain management and reperfusion.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t1.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A post-operative patient develops sudden onset dyspnea, pleuritic chest pain, and hemoptysis 48 hours after abdominal surgery. The nurse suspects a pulmonary embolism. Which diagnostic test is the <strong>gold standard</strong> for confirmation?</p><ol type=""A""><li>D-dimer blood test</li><li>Ventilation-perfusion (V/Q) scan</li><li>CT pulmonary angiography</li><li>Chest X-ray</li></ol></div>",
            DifficultyLevel = 3, IsActive = true,
            CorrectAnswer = "C",
            Explanation = "CT pulmonary angiography (CTPA) is the gold standard for diagnosing pulmonary embolism. D-dimer is a screening test, V/Q scan is used when CTPA is contraindicated, and chest X-ray is non-specific.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t1.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A nurse is caring for a patient with a stage III pressure ulcer on the sacrum. Which wound care intervention is most appropriate?</p><ol type=""A""><li>Clean the wound with hydrogen peroxide and apply a dry gauze dressing</li><li>Irrigate with normal saline and apply a hydrocolloid dressing</li><li>Apply a heating pad to promote circulation</li><li>Leave the wound open to air</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "Stage III pressure ulcers should be irrigated with normal saline and covered with a moisture-retentive dressing like hydrocolloid to promote granulation. Hydrogen peroxide is cytotoxic to healing tissue.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t1.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>Which of the following is the most appropriate nursing intervention for a patient experiencing a vasovagal response during a blood draw?</p><ol type=""A""><li>Administer atropine intravenously</li><li>Place the patient in the Trendelenburg position</li><li>Apply a cold compress to the forehead</li><li>Have the patient breathe into a paper bag</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "Trendelenburg position (feet elevated above head) promotes venous return and cerebral perfusion during a vasovagal episode. Atropine is reserved for symptomatic bradycardia in emergency settings.",
            CreatedAt = now
        });

        // --- TB1 / Topic 2: Pharmacology ---
        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t2.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A nurse is preparing to administer heparin 5,000 units subcutaneously. The vial contains 10,000 units/mL. How many mL should the nurse administer?</p><ol type=""A""><li>0.25 mL</li><li>0.5 mL</li><li>1.0 mL</li><li>2.0 mL</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "Using the formula D/H × Q: (5,000 units / 10,000 units) × 1 mL = 0.5 mL. Always verify heparin doses independently before administration.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t2.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A patient is prescribed digoxin 0.25 mg orally daily. Which assessment finding would indicate digoxin toxicity?</p><ol type=""A""><li>Heart rate of 88 bpm and blood pressure 120/80 mmHg</li><li>Nausea, vomiting, and visual disturbances (yellow halo)</li><li>Urine output of 60 mL/hour</li><li>Serum potassium level of 4.0 mEq/L</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "Classic signs of digoxin toxicity include anorexia, nausea, vomiting, and visual disturbances such as yellow-green halos around lights. Hypokalemia increases the risk of digoxin toxicity.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t2.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>Which statement about metformin therapy is <strong>true</strong>?</p><ol type=""A""><li>It causes significant weight gain</li><li>It should be temporarily discontinued before contrast dye procedures</li><li>It works by stimulating pancreatic insulin secretion</li><li>It has no effect on HbA1c levels</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "Metformin should be stopped before and 48 hours after contrast dye procedures due to the risk of lactic acidosis. It works by decreasing hepatic glucose production, not by stimulating insulin secretion.",
            CreatedAt = now
        });

        // --- TB2 / Topic 3: Maternal & Child Health ---
        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t3.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A nurse is assessing a newborn immediately after delivery. The APGAR scores are 7 at 1 minute and 9 at 5 minutes. Which finding would <strong>most likely</strong> account for the loss of 3 points at the 1-minute assessment?</p><ol type=""A""><li>Heart rate of 140 bpm</li><li>Weak cry and some flexion of extremities</li><li>Respiratory rate of 40 breaths per minute</li><li>Pink color of the trunk with bluish hands and feet</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "APGAR scores of 7 indicate a score of 1 was deducted in each of 3 categories. A weak cry (respiratory effort) and some flexion (muscle tone) are common reasons for initial deductions. Acrocyanosis (blue hands/feet) is normal in newborns.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t3.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>Which immunization is commonly administered to infants at the 2-month well-child visit?</p>
            <p><em>Select all that apply:</em></p>
            <ol type=""A""><li>Hepatitis B (HepB)</li><li>Rotavirus (RV)</li><li>Measles, Mumps, Rubella (MMR)</li><li>Diphtheria, Tetanus, Pertussis (DTaP)</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "A",
            Explanation = "At 2 months, infants typically receive HepB, RV, DTaP, Hib, PCV13, and IPV. MMR is given at 12-15 months.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t3.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A pregnant woman at 28 weeks gestation reports persistent heartburn and difficulty sleeping. Which recommendation should the nurse prioritize?</p><ol type=""A""><li>Lie flat on the back immediately after eating</li><li>Eat smaller, more frequent meals and avoid spicy foods</li><li>Take sodium bicarbonate after each meal</li><li>Increase caffeine intake to stay awake during the day</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "Smaller frequent meals and avoiding trigger foods (spicy, greasy) help manage pregnancy-related GERD. Lying flat worsens reflux, sodium bicarbonate can cause fluid retention, and caffeine should be limited in pregnancy.",
            CreatedAt = now
        });

        // --- TB2 / Topic 4: Mental Health Nursing ---
        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t4.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A nurse is caring for a patient diagnosed with major depressive disorder who states, ""There is no point in trying anymore. Nothing will ever get better."" Which is the nurse's <strong>best</strong> therapeutic response?</p><ol type=""A""><li>""You should focus on the positive aspects of your life.""</li><li>""I am here with you, and we will work through this together.""</li><li>""Many people feel this way, but they get better with time.""</li><li>""Why do you feel there is no point in trying?""</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "The therapeutic response offers presence and partnership, which supports the patient without minimizing feelings. Avoid giving advice (A), false reassurance (C), or asking \"why\" which can feel accusatory (D).",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t4.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A patient with bipolar disorder is currently in an acute manic episode. Which nursing intervention should the nurse include in the care plan?</p><ol type=""A""><li>Encourage the patient to attend group therapy sessions</li><li>Provide a quiet, low-stimulation environment</li><li>Allow the patient to set their own daily schedule</li><li>Offer high-caffeine beverages to maintain energy</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "During acute mania, reducing environmental stimuli is crucial to prevent escalation. Group therapy and self-scheduling can overstimulate. Caffeine should be avoided as it exacerbates manic symptoms.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t4.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>Which of the following is a <strong>negative symptom</strong> of schizophrenia?</p><ol type=""A""><li>Hallucinations</li><li>Social withdrawal</li><li>Delusions</li><li>Disorganized speech</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "Negative symptoms of schizophrenia include social withdrawal, flat affect, avolition, and anhedonia. Hallucinations, delusions, and disorganized speech are positive symptoms.",
            CreatedAt = now
        });

        // --- TB3 / Topic 5: Safe & Effective Care Environment ---
        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t5.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A nurse is preparing to insert an indwelling urinary catheter. Which hand hygiene technique is required before this procedure?</p><ol type=""A""><li>Social hand washing (30 seconds with soap and water)</li><li>Antiseptic hand rub (alcohol-based, 15 seconds)</li><li>Surgical hand antisepsis (3–5 minutes with antimicrobial soap)</li><li>Standard hand washing (15 seconds with plain soap)</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "C",
            Explanation = "Catheter insertion is a sterile procedure requiring surgical hand antisepsis (3-5 minute scrub). This reduces the risk of catheter-associated urinary tract infections (CAUTI).",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t5.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A fire breaks out in a hospital utility room. Which action should the nurse take first according to the RACE acronym?</p><ol type=""A""><li>Extinguish the fire using the nearest extinguisher</li><li>Rescue patients in immediate danger</li><li>Close all doors to contain the fire</li><li>Activate the fire alarm</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "RACE stands for: Rescue (remove patients from danger), Alarm (activate alarm), Contain (close doors), Extinguish (use extinguisher). Patient safety is always the first priority.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t5.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>Which of the following is an example of a <strong>sentinel event</strong> as defined by The Joint Commission?</p><ol type=""A""><li>A patient's blood pressure reading is not documented for 4 hours</li><li>A patient receives a transfusion of the incorrect blood type</li><li>A nurse administers a vitamin instead of an antibiotic</li><li>An intravenous pump alarms due to occlusion</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "A sentinel event is an unexpected occurrence involving death or serious physical/psychological injury. Transfusion of incompatible blood products is a classic sentinel event requiring immediate root cause analysis.",
            CreatedAt = now
        });

        // --- TB3 / Topic 6: Physiological Integrity ---
        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t6.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A nurse is assessing fluid balance in a patient with congestive heart failure. Which finding indicates <strong>fluid volume excess</strong>?</p><ol type=""A""><li>Flat neck veins when the patient is supine</li><li>Bilateral crackles in the lung bases</li><li>Serum sodium of 138 mEq/L</li><li>Urine specific gravity of 1.015</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "Bilateral crackles (rales) in the lung bases indicate pulmonary congestion from fluid overload in heart failure. Distended neck veins, peripheral edema, and weight gain are also key indicators.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t6.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>Which laboratory value is most concerning in a patient receiving furosemide therapy?</p><ol type=""A""><li>Serum potassium of 3.0 mEq/L</li><li>Serum sodium of 140 mEq/L</li><li>Serum calcium of 9.5 mg/dL</li><li>Serum magnesium of 2.0 mg/dL</li></ol></div>",
            DifficultyLevel = 2, IsActive = true,
            CorrectAnswer = "A",
            Explanation = "Furosemide (loop diuretic) causes potassium depletion. A serum K+ of 3.0 mEq/L indicates hypokalemia, which increases the risk of cardiac arrhythmias. Normal potassium range is 3.5–5.0 mEq/L.",
            CreatedAt = now
        });

        questions.Add(new Question
        {
            Id = Guid.NewGuid(), TopicId = t6.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A nurse is preparing a patient for magnetic resonance imaging (MRI). Which question is most critical to ask before the procedure?</p><ol type=""A""><li>""Have you eaten anything in the last 4 hours?""</li><li>""Do you have any implanted metal devices or pacemakers?""</li><li>""Are you allergic to shellfish or iodine?""</li><li>""Have you had a CT scan recently?""</li></ol></div>",
            DifficultyLevel = 1, IsActive = true,
            CorrectAnswer = "B",
            Explanation = "MRI uses a strong magnetic field. Implanted metal devices (pacemakers, aneurysm clips, cochlear implants) are absolute contraindications as they can move, heat up, or malfunction during scanning.",
            CreatedAt = now
        });

        foreach (var q in questions)
            q.QuestionType = QuestionType.MultipleChoice;

        context.Questions.AddRange(questions);
        await context.SaveChangesAsync();

        // ── Question Options (parsed from HTML) ─────────────────
        var allSeededQuestions = questions.ToList();

        // ── Question with Attachment (image) ───────────────────
        var imgQuestion = new Question
        {
            Id = Guid.NewGuid(), TopicId = t1.Id, ExpertId = expertUser.Id,
            Body = @"<div class=""question-body""><p>A nurse is examining the wound shown in the image below. Based on the presentation, which stage pressure ulcer is this?</p><p><img src=""/assets/images/wound-stage3.jpg"" alt=""Photograph showing a deep open wound with visible subcutaneous tissue but no exposed bone or tendon"" style=""max-width:100%;border-radius:8px;margin:12px 0;"" /></p><ol type=""A""><li>Stage I — Non-blanchable erythema</li><li>Stage II — Partial-thickness skin loss</li><li>Stage III — Full-thickness skin loss with visible subcutaneous tissue</li><li>Stage IV — Full-thickness tissue loss with exposed bone</li></ol></div>",
            QuestionType = QuestionType.MultipleChoice, DifficultyLevel = 3, IsActive = true,
            CorrectAnswer = "C",
            Explanation = "A Stage III pressure ulcer presents as full-thickness skin loss with visible subcutaneous fat. Bone, tendon, or muscle are not exposed (which would indicate Stage IV). The wound depth varies by anatomical location.",
            CreatedAt = now
        };
        context.Questions.Add(imgQuestion);
        await context.SaveChangesAsync();

        allSeededQuestions.Add(imgQuestion);

        // ── Parse and seed QuestionOptions from HTML bodies ────
        var options = new List<QuestionOption>();
        var letters = new[] { "A", "B", "C", "D", "E", "F" };
        foreach (var q in allSeededQuestions)
        {
            var optMatches = System.Text.RegularExpressions.Regex.Matches(q.Body,
                @"<li>(.*?)</li>",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            var order = 0;
            foreach (System.Text.RegularExpressions.Match m in optMatches)
            {
                var letter = letters[order];
                var optionText = System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(m.Groups[1].Value, @"<[^>]+>", "").Trim());
                options.Add(new QuestionOption
                {
                    Id = Guid.NewGuid(),
                    QuestionId = q.Id,
                    OptionLetter = letter,
                    OptionText = optionText,
                    IsCorrect = string.Equals(letter, q.CorrectAnswer, System.StringComparison.OrdinalIgnoreCase),
                    DisplayOrder = order + 1
                });
                order++;
            }
        }
        context.QuestionOptions.AddRange(options);
        await context.SaveChangesAsync();

        var imgAttachment = new QuestionAttachment
        {
            Id = Guid.NewGuid(),
            QuestionId = imgQuestion.Id,
            FilePathUrl = "/assets/images/wound-stage3.jpg",
            FileType = AttachmentFileType.Image,
            DisplayOrder = 1,
            AltText = "Photograph showing a deep open wound with visible subcutaneous tissue but no exposed bone or tendon",
            LanguageCode = "en"
        };
        context.QuestionAttachments.Add(imgAttachment);
        await context.SaveChangesAsync();

        // ── QuestionAnswers (expert model answers) ──────────────
        var answers = questions.Concat(new[] { imgQuestion }).Select(q => new QuestionAnswer
        {
            Id = Guid.NewGuid(),
            QuestionId = q.Id,
            ExpertId = expertUser.Id,
            CorrectAnswer = GetFullCorrectAnswerText(q.CorrectAnswer, q.Body),
            Explanation = q.Explanation
        }).ToList();
        context.QuestionAnswers.AddRange(answers);
        await context.SaveChangesAsync();

        // ── Exams ──────────────────────────────────────────────
        var exam1 = new Exam
        {
            Id = Guid.NewGuid(), TestBankId = tb1.Id, ExpertId = expertUser.Id,
            Title = "QCHP RN General Nursing Assessment",
            Description = "A comprehensive 30-question assessment covering medical-surgical nursing and pharmacology for the QCHP RN licensing exam.",
            DurationMinutes = 60, PassScore = 70,
            NavigationType = NavigationType.Free, Status = ExamStatus.Published,
            Price = 49.99m, CreatedAt = now
        };

        var exam2 = new Exam
        {
            Id = Guid.NewGuid(), TestBankId = tb2.Id, ExpertId = expertUser.Id,
            Title = "DHA Nursing License — Maternal & Mental Health",
            Description = "Focused assessment on maternal-child health and mental health nursing for the DHA/HAAD nursing license exam.",
            DurationMinutes = 45, PassScore = 65,
            NavigationType = NavigationType.Linear, Status = ExamStatus.Published,
            Price = 39.99m, CreatedAt = now
        };

        var exam3 = new Exam
        {
            Id = Guid.NewGuid(), TestBankId = tb3.Id, ExpertId = expertUser.Id,
            Title = "NCLEX-RN Practice Test — Care Environment",
            Description = "Simulated NCLEX-RN exam focusing on safe and effective care environment and physiological integrity client needs.",
            DurationMinutes = 30, PassScore = 60,
            NavigationType = NavigationType.Free, Status = ExamStatus.Published,
            Price = 0m, CreatedAt = now
        };

        context.Exams.AddRange(exam1, exam2, exam3);
        await context.SaveChangesAsync();

        // ── Exam Compositions ──────────────────────────────────
        context.ExamCompositions.AddRange(
            new ExamComposition { Id = Guid.NewGuid(), ExamId = exam1.Id, TopicId = t1.Id, QuestionCount = 4 },
            new ExamComposition { Id = Guid.NewGuid(), ExamId = exam1.Id, TopicId = t2.Id, QuestionCount = 3 },
            new ExamComposition { Id = Guid.NewGuid(), ExamId = exam2.Id, TopicId = t3.Id, QuestionCount = 3 },
            new ExamComposition { Id = Guid.NewGuid(), ExamId = exam2.Id, TopicId = t4.Id, QuestionCount = 3 },
            new ExamComposition { Id = Guid.NewGuid(), ExamId = exam3.Id, TopicId = t5.Id, QuestionCount = 3 },
            new ExamComposition { Id = Guid.NewGuid(), ExamId = exam3.Id, TopicId = t6.Id, QuestionCount = 3 }
        );
        await context.SaveChangesAsync();

        // ── Payments (Completed) ────────────────────────────────
        context.Payments.AddRange(
            new Payment { Id = Guid.NewGuid(), CandidateId = candidateUser.Id, ExamId = exam1.Id, Amount = exam1.Price, Currency = "QAR", Status = PaymentStatus.Completed, PaidAt = now, CreatedAt = now },
            new Payment { Id = Guid.NewGuid(), CandidateId = candidateUser.Id, ExamId = exam2.Id, Amount = exam2.Price, Currency = "QAR", Status = PaymentStatus.Completed, PaidAt = now, CreatedAt = now },
            new Payment { Id = Guid.NewGuid(), CandidateId = candidateUser.Id, ExamId = exam3.Id, Amount = exam3.Price, Currency = "QAR", Status = PaymentStatus.Completed, PaidAt = now, CreatedAt = now }
        );
        await context.SaveChangesAsync();
    }

    public static async Task SeedMathExamAsync(ApplicationDbContext context)
    {
        if (await context.TestBanks.AnyAsync(tb => tb.Name == "Math Assessment"))
            return;

        var now = DateTimeOffset.UtcNow;
        var expertUser = await context.Users.FirstOrDefaultAsync(u => u.Email == "expert@proexam.com");
        if (expertUser is null)
            return;

        var mathBank = new TestBank
        {
            Id = Guid.NewGuid(),
            Name = "Math Assessment",
            Country = "International",
            CertificationType = "Arithmetic",
            Description = "Simple single-digit plus double-digit addition problems.",
            CreatedBy = expertUser.Id,
            CreatedAt = now
        };

        var mathTopic = new Topic
        {
            Id = Guid.NewGuid(),
            TestBankId = mathBank.Id,
            Name = "Basic Addition",
            Description = "Single-digit + double-digit addition",
            TotalQuestions = 50
        };

        context.TestBanks.Add(mathBank);
        context.Topics.Add(mathTopic);
        await context.SaveChangesAsync();

        var rng = new Random(42);
        var questions = new List<Question>();
        var answers = new List<QuestionAnswer>();

        for (int i = 0; i < 50; i++)
        {
            int singleDigit = rng.Next(1, 10);
            int doubleDigit = rng.Next(10, 100);
            int correctAnswer = singleDigit + doubleDigit;

            var wrongs = new HashSet<int>();
            while (wrongs.Count < 3)
            {
                int offset = rng.Next(-20, 21);
                if (offset == 0) offset = 1;
                int wrong = correctAnswer + offset;
                if (wrong != correctAnswer && wrong >= 0)
                    wrongs.Add(wrong);
            }

            var allOptions = new[] { correctAnswer }.Concat(wrongs).OrderBy(_ => rng.Next()).ToList();
            int correctIndex = allOptions.IndexOf(correctAnswer);
            char correctLetter = "ABCD"[correctIndex];

            var question = new Question
            {
                Id = Guid.NewGuid(),
                TopicId = mathTopic.Id,
                ExpertId = expertUser.Id,
                Body = $"<div class=\"question-body\"><p>What is {singleDigit} + {doubleDigit}?</p></div>",
                QuestionType = QuestionType.MultipleChoice,
                DifficultyLevel = 1,
                IsActive = true,
                CorrectAnswer = correctLetter.ToString(),
                Explanation = $"{singleDigit} + {doubleDigit} = {correctAnswer}",
                CreatedAt = now,
                Options = allOptions.Select((val, idx) => new QuestionOption
                {
                    Id = Guid.NewGuid(),
                    OptionLetter = "ABCD"[idx].ToString(),
                    OptionText = val.ToString(),
                    IsCorrect = val == correctAnswer,
                    DisplayOrder = idx + 1
                }).ToList()
            };

            questions.Add(question);

            answers.Add(new QuestionAnswer
            {
                Id = Guid.NewGuid(),
                QuestionId = question.Id,
                ExpertId = expertUser.Id,
                CorrectAnswer = $"{correctLetter}. {correctAnswer}",
                Explanation = $"{singleDigit} + {doubleDigit} = {correctAnswer}"
            });
        }

        context.Questions.AddRange(questions);
        context.QuestionAnswers.AddRange(answers);
        await context.SaveChangesAsync();

        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            TestBankId = mathBank.Id,
            ExpertId = expertUser.Id,
            Title = "50 Math Addition Questions",
            Description = "50 simple single-digit plus double-digit addition problems for UI/UX testing.",
            DurationMinutes = 30,
            PassScore = 70,
            NavigationType = NavigationType.Free,
            Status = ExamStatus.Published,
            Price = 0m,
            CreatedAt = now
        };

        context.Exams.Add(exam);
        await context.SaveChangesAsync();

        context.ExamCompositions.Add(new ExamComposition
        {
            Id = Guid.NewGuid(),
            ExamId = exam.Id,
            TopicId = mathTopic.Id,
            QuestionCount = 50
        });

        await context.SaveChangesAsync();

        var candidateUser = await context.Users.FirstOrDefaultAsync(u => u.Email == "kgharaybehdev@gmail.com");
        if (candidateUser is not null)
        {
            context.Payments.Add(new Payment
            {
                Id = Guid.NewGuid(),
                CandidateId = candidateUser.Id,
                ExamId = exam.Id,
                Amount = 0m,
                Currency = "QAR",
                Status = PaymentStatus.Completed,
                PaidAt = now,
                CreatedAt = now
            });
            await context.SaveChangesAsync();
        }
    }

    private static string GetFullCorrectAnswerText(string optionLetter, string questionBody)
    {
        var match = System.Text.RegularExpressions.Regex.Match(
            questionBody,
            $@"<li>\s*{optionLetter}\.\s*(.*?)</li>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        if (match.Success)
            return $"{optionLetter}. {match.Groups[1].Value.Trim()}";

        return optionLetter;
    }
}
