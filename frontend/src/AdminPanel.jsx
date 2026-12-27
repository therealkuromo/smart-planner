
import { useCallback, useEffect, useState } from "react";
import "./AdminPanel.css";

const API = "http://localhost:5013";

const TABS = [
  { id: "terms", label: "ترم‌های تحصیلی" },
  { id: "courses", label: "دروس" },
  { id: "instructors", label: "استادان" },
  { id: "groups", label: "گروه‌های درسی" },
  { id: "meetings", label: "جلسات کلاسی" },
  { id: "relations", label: "روابط دروس" },
];

const DAYS = [
  "شنبه",
  "یکشنبه",
  "دوشنبه",
  "سه‌شنبه",
  "چهارشنبه",
  "پنجشنبه",
  "جمعه",
];

const EMPTY_TERM = {
  code: "",
  title: "",
  startDate: "",
  endDate: "",
};

const EMPTY_COURSE = {
  code: "",
  name: "",
  credits: 3,
  type: 0,
};

const EMPTY_INSTRUCTOR = {
  firstName: "",
  lastName: "",
  personnelCode: "",
  phoneNumber: "",
};

const EMPTY_GROUP = {
  groupNumber: "",
  capacity: 30,
};

const EMPTY_MEETING = {
  dayOfWeek: 0,
  startTime: "08:00",
  endTime: "10:00",
};

const EMPTY_RELATION = {
  relatedCourseId: "",
  type: 0,
};

async function api(path, options = {}) {
  const response = await fetch(`${API}${path}`, {
    ...options,
    headers: {
      ...(options.body ? { "Content-Type": "application/json" } : {}),
      ...options.headers,
    },
  });

  const text = await response.text();
  let data = null;

  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = text;
    }
  }

  if (!response.ok) {
    const message =
      typeof data === "string"
        ? data
        : data?.message ||
          data?.Message ||
          data?.title ||
          data?.detail ||
          `خطای سرور (${response.status})`;

    throw new Error(message);
  }

  return data;
}

function ActionButton({
  children,
  onClick,
  variant = "primary",
  disabled = false,
  type = "button",
}) {
  return (
    <button
      type={type}
      className={`admin-btn ${variant}`}
      onClick={onClick}
      disabled={disabled}
    >
      {children}
    </button>
  );
}

function Field({ label, children }) {
  return (
    <label className="admin-field">
      <span>{label}</span>
      {children}
    </label>
  );
}

function Input({ label, ...props }) {
  return (
    <Field label={label}>
      <input className="admin-input" {...props} />
    </Field>
  );
}

function Select({ label, children, ...props }) {
  return (
    <Field label={label}>
      <select className="admin-input" {...props}>
        {children}
      </select>
    </Field>
  );
}

function EmptyState({ children = "موردی برای نمایش وجود ندارد." }) {
  return <div className="admin-empty">{children}</div>;
}

function AdminPanel() {
  const [activeTab, setActiveTab] = useState("terms");

  const [terms, setTerms] = useState([]);
  const [activeTermId, setActiveTermId] = useState("");

  const [courses, setCourses] = useState([]);
  const [allCourses, setAllCourses] = useState([]);
  const [instructors, setInstructors] = useState([]);
  const [groups, setGroups] = useState([]);
  const [meetings, setMeetings] = useState([]);
  const [relations, setRelations] = useState([]);

  const [selectedCourseId, setSelectedCourseId] = useState("");
  const [selectedGroupId, setSelectedGroupId] = useState("");

  const [termForm, setTermForm] = useState(EMPTY_TERM);
  const [courseForm, setCourseForm] = useState(EMPTY_COURSE);
  const [instructorForm, setInstructorForm] = useState(EMPTY_INSTRUCTOR);
  const [groupForm, setGroupForm] = useState(EMPTY_GROUP);
  const [meetingForm, setMeetingForm] = useState(EMPTY_MEETING);
  const [relationForm, setRelationForm] = useState(EMPTY_RELATION);

  const [editingId, setEditingId] = useState(null);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const activeTerm = terms.find(
    (term) => term.id === activeTermId
  );

  const showError = (message) => {
    setError(message || "عملیات با خطا مواجه شد.");
    setSuccess("");
  };

  const showSuccess = (message) => {
    setSuccess(message);
    setError("");
  };

  const run = async (callback, successMessage) => {
    setBusy(true);
    setError("");
    setSuccess("");

    try {
      await callback();

      if (successMessage) {
        showSuccess(successMessage);
      }
    } catch (err) {
      showError(err.message);
    } finally {
      setBusy(false);
    }
  };

  const loadTerms = useCallback(async () => {
    const result = await api("/api/academic-terms");
    const list = Array.isArray(result) ? result : [];

    setTerms(list);

    const active = list.find(
      (term) => term.status === 1 || term.status === "Active"
    );

    setActiveTermId((current) => {
      if (current && list.some((term) => term.id === current)) {
        return current;
      }

      return active?.id || list[0]?.id || "";
    });
  }, []);

  const loadCourses = useCallback(async () => {
    if (!activeTermId) {
      setCourses([]);
      return;
    }

    const result = await api(
      `/api/courses?academicTermId=${activeTermId}`
    );

    setCourses(Array.isArray(result) ? result : []);
  }, [activeTermId]);

  // دریافت دروس تمام ترم‌ها برای استفاده در روابط آموزشی
  const loadAllCourses = useCallback(async () => {
    if (!terms.length) {
      setAllCourses([]);
      return;
    }

    const results = await Promise.all(
      terms.map((term) =>
        api(`/api/courses?academicTermId=${term.id}`)
      )
    );

    setAllCourses(
      results.flatMap((result) =>
        Array.isArray(result) ? result : []
      )
    );
  }, [terms]);

  const loadInstructors = useCallback(async () => {
    const result = await api("/api/instructors");
    setInstructors(Array.isArray(result) ? result : []);
  }, []);

  const loadGroups = useCallback(async () => {
    if (!selectedCourseId) {
      setGroups([]);
      return;
    }

    const result = await api(
      `/api/course-groups?courseId=${selectedCourseId}`
    );

    setGroups(Array.isArray(result) ? result : []);
  }, [selectedCourseId]);

  const loadMeetings = useCallback(async () => {
    if (!selectedGroupId) {
      setMeetings([]);
      return;
    }

    const result = await api(
      `/api/class-meetings?courseGroupId=${selectedGroupId}`
    );

    setMeetings(Array.isArray(result) ? result : []);
  }, [selectedGroupId]);

  const loadRelations = useCallback(async () => {
    if (!selectedCourseId) {
      setRelations([]);
      return;
    }

    const result = await api(
      `/api/course-relations?courseId=${selectedCourseId}`
    );

    setRelations(Array.isArray(result) ? result : []);
  }, [selectedCourseId]);

  useEffect(() => {
    const initialize = async () => {
      setLoading(true);

      try {
        await Promise.all([
          loadTerms(),
          loadInstructors(),
        ]);
      } catch (err) {
        showError(err.message);
      } finally {
        setLoading(false);
      }
    };

    initialize();
  }, [loadTerms, loadInstructors]);

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      try {
        await loadCourses();
      } catch (err) {
        if (!cancelled) showError(err.message);
      }
    };

    load();

    return () => {
      cancelled = true;
    };
  }, [loadCourses]);

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      try {
        await loadGroups();
      } catch (err) {
        if (!cancelled) showError(err.message);
      }
    };

    load();

    return () => {
      cancelled = true;
    };
  }, [loadGroups]);

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      try {
        await loadMeetings();
      } catch (err) {
        if (!cancelled) showError(err.message);
      }
    };

    load();

    return () => {
      cancelled = true;
    };
  }, [loadMeetings]);

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      try {
        await loadRelations();
      } catch (err) {
        if (!cancelled) showError(err.message);
      }
    };

    load();

    return () => {
      cancelled = true;
    };
  }, [loadRelations]);

  // فقط هنگام ورود به بخش روابط، فهرست کامل دروس دریافت می‌شود.
  useEffect(() => {
    if (activeTab !== "relations") return;

    let cancelled = false;

    const load = async () => {
      try {
        await loadAllCourses();
      } catch (err) {
        if (!cancelled) showError(err.message);
      }
    };

    load();

    return () => {
      cancelled = true;
    };
  }, [activeTab, loadAllCourses]);

  const resetForms = () => {
    setEditingId(null);
    setTermForm(EMPTY_TERM);
    setCourseForm(EMPTY_COURSE);
    setInstructorForm(EMPTY_INSTRUCTOR);
    setGroupForm(EMPTY_GROUP);
    setMeetingForm(EMPTY_MEETING);
    setRelationForm(EMPTY_RELATION);
  };

  const editTerm = (term) => {
    setEditingId(term.id);

    setTermForm({
      code: term.code || "",
      title: term.title || "",
      startDate: term.startDate?.slice(0, 10) || "",
      endDate: term.endDate?.slice(0, 10) || "",
    });
  };

  const saveTerm = async (event) => {
    event.preventDefault();

    await run(async () => {
      if (editingId) {
        await api(`/api/academic-terms/${editingId}`, {
          method: "PUT",
          body: JSON.stringify(termForm),
        });
      } else {
        await api("/api/academic-terms", {
          method: "POST",
          body: JSON.stringify(termForm),
        });
      }

      resetForms();
      await loadTerms();
    }, "ترم با موفقیت ذخیره شد.");
  };

  const activateTerm = async (id) => {
    await run(async () => {
      await api(`/api/academic-terms/${id}/activate`, {
        method: "POST",
      });

      await loadTerms();
    }, "ترم فعال تغییر کرد.");
  };

  const deleteTerm = async (id) => {
    if (!window.confirm("آیا از حذف این ترم مطمئن هستید؟")) return;

    await run(async () => {
      await api(`/api/academic-terms/${id}`, {
        method: "DELETE",
      });

      await loadTerms();
      await loadAllCourses();
    }, "ترم حذف شد.");
  };

  const editCourse = (course) => {
    setEditingId(course.id);

    setCourseForm({
      code: course.code || "",
      name: course.name || "",
      credits: course.credits ?? 3,
      type: course.type ?? 0,
    });
  };

  const saveCourse = async (event) => {
    event.preventDefault();

    if (!activeTermId) {
      showError("ابتدا یک ترم تحصیلی ایجاد یا انتخاب کن.");
      return;
    }

    await run(async () => {
      if (editingId) {
        await api(`/api/courses/${editingId}`, {
          method: "PUT",
          body: JSON.stringify({
            name: courseForm.name,
            credits: Number(courseForm.credits),
            type: Number(courseForm.type),
            isActive: true,
          }),
        });
      } else {
        await api("/api/courses", {
          method: "POST",
          body: JSON.stringify({
            ...courseForm,
            academicTermId: activeTermId,
            credits: Number(courseForm.credits),
            type: Number(courseForm.type),
          }),
        });
      }

      resetForms();
      await loadCourses();

      if (activeTab === "relations") {
        await loadAllCourses();
      }
    }, "درس با موفقیت ذخیره شد.");
  };

  const deleteCourse = async (id) => {
    if (!window.confirm("آیا از حذف این درس مطمئن هستید؟")) return;

    await run(async () => {
      await api(`/api/courses/${id}`, {
        method: "DELETE",
      });

      await loadCourses();
      await loadAllCourses();
    }, "درس حذف شد.");
  };

  const editInstructor = (instructor) => {
    setEditingId(instructor.id);

    setInstructorForm({
      firstName: instructor.firstName || "",
      lastName: instructor.lastName || "",
      personnelCode: instructor.personnelCode || "",
      phoneNumber: instructor.phoneNumber || "",
    });
  };

  const saveInstructor = async (event) => {
    event.preventDefault();

    await run(async () => {
      const method = editingId ? "PUT" : "POST";

      const url = editingId
        ? `/api/instructors/${editingId}`
        : "/api/instructors";

      await api(url, {
        method,
        body: JSON.stringify(instructorForm),
      });

      resetForms();
      await loadInstructors();
    }, "اطلاعات استاد ذخیره شد.");
  };

  const deleteInstructor = async (id) => {
    if (!window.confirm("آیا از حذف این استاد مطمئن هستید؟")) return;

    await run(async () => {
      await api(`/api/instructors/${id}`, {
        method: "DELETE",
      });

      await loadInstructors();
    }, "استاد حذف شد.");
  };

  const editGroup = (group) => {
    setEditingId(group.id);

    setGroupForm({
      groupNumber: group.groupNumber ?? "",
      capacity: group.capacity ?? 30,
    });
  };

  const saveGroup = async (event) => {
    event.preventDefault();

    if (!selectedCourseId) {
      showError("ابتدا یک درس انتخاب کن.");
      return;
    }

    await run(async () => {
      if (editingId) {
        await api(`/api/course-groups/${editingId}`, {
          method: "PUT",
          body: JSON.stringify({
            groupNumber: Number(groupForm.groupNumber),
            capacity: Number(groupForm.capacity),
          }),
        });
      } else {
        await api("/api/course-groups", {
          method: "POST",
          body: JSON.stringify({
            courseId: selectedCourseId,
            groupNumber: Number(groupForm.groupNumber),
            capacity: Number(groupForm.capacity),
          }),
        });
      }

      resetForms();
      await loadGroups();
    }, "گروه درسی ذخیره شد.");
  };

  const deleteGroup = async (id) => {
    if (!window.confirm("آیا از حذف این گروه مطمئن هستید؟")) return;

    await run(async () => {
      await api(`/api/course-groups/${id}`, {
        method: "DELETE",
      });

      if (selectedGroupId === id) {
        setSelectedGroupId("");
      }

      await loadGroups();
    }, "گروه درسی حذف شد.");
  };

  const assignInstructor = async (groupId, instructorId) => {
    await run(async () => {
      if (instructorId) {
        await api(
          `/api/course-groups/${groupId}/instructor/${instructorId}`,
          { method: "PUT" }
        );
      } else {
        await api(`/api/course-groups/${groupId}/instructor`, {
          method: "DELETE",
        });
      }

      await loadGroups();
    }, "استاد گروه به‌روزرسانی شد.");
  };

  const editMeeting = (meeting) => {
    setEditingId(meeting.id);

    const day =
      typeof meeting.dayOfWeek === "number"
        ? meeting.dayOfWeek
        : DAYS.indexOf(meeting.dayOfWeek);

    setMeetingForm({
      dayOfWeek: day >= 0 ? day : 0,
      startTime: meeting.startTime?.slice(0, 5) || "08:00",
      endTime: meeting.endTime?.slice(0, 5) || "10:00",
    });
  };

  const saveMeeting = async (event) => {
    event.preventDefault();

    if (!selectedGroupId) {
      showError("ابتدا یک گروه درسی انتخاب کن.");
      return;
    }

    await run(async () => {
      const body = {
        dayOfWeek: Number(meetingForm.dayOfWeek),
        startTime: meetingForm.startTime,
        endTime: meetingForm.endTime,
      };

      if (editingId) {
        await api(`/api/class-meetings/${editingId}`, {
          method: "PUT",
          body: JSON.stringify(body),
        });
      } else {
        await api("/api/class-meetings", {
          method: "POST",
          body: JSON.stringify({
            courseGroupId: selectedGroupId,
            ...body,
          }),
        });
      }

      resetForms();
      await loadMeetings();
    }, "جلسه کلاسی ذخیره شد.");
  };

  const deleteMeeting = async (id) => {
    if (!window.confirm("آیا از حذف این جلسه مطمئن هستید؟")) return;

    await run(async () => {
      await api(`/api/class-meetings/${id}`, {
        method: "DELETE",
      });

      await loadMeetings();
    }, "جلسه حذف شد.");
  };

  const saveRelation = async (event) => {
    event.preventDefault();

    if (!selectedCourseId || !relationForm.relatedCourseId) {
      showError("درس اصلی و درس مرتبط را انتخاب کن.");
      return;
    }

    if (selectedCourseId === relationForm.relatedCourseId) {
      showError("یک درس نمی‌تواند با خودش رابطه داشته باشد.");
      return;
    }

    await run(async () => {
      await api("/api/course-relations", {
        method: "POST",
        body: JSON.stringify({
          courseId: selectedCourseId,
          relatedCourseId: relationForm.relatedCourseId,
          type: Number(relationForm.type),
        }),
      });

      setRelationForm(EMPTY_RELATION);
      await loadRelations();
    }, "رابطه دروس ثبت شد.");
  };

  const deleteRelation = async (id) => {
    if (!window.confirm("آیا از حذف این رابطه مطمئن هستید؟")) return;

    await run(async () => {
      await api(`/api/course-relations/${id}`, {
        method: "DELETE",
      });

      await loadRelations();
    }, "رابطه حذف شد.");
  };

  const instructorName = (instructor) => {
    if (!instructor) return "تعیین نشده";

    return (
      instructor.fullName ||
      `${instructor.firstName || ""} ${instructor.lastName || ""}`.trim() ||
      "بدون نام"
    );
  };

  const getDayName = (day) => {
    if (typeof day === "number") {
      return DAYS[day] || "نامشخص";
    }

    return day || "نامشخص";
  };

  const isActive = (term) =>
    term.status === 1 || term.status === "Active";

  const getCourseTerm = (course) =>
    terms.find((term) => term.id === course?.academicTermId);

  const renderTerms = () => (
    <>
      <form className="admin-form" onSubmit={saveTerm}>
        <h3>{editingId ? "ویرایش ترم" : "ایجاد ترم جدید"}</h3>

        <div className="admin-form-grid">
          <Input
            label="کد ترم"
            value={termForm.code}
            onChange={(e) =>
              setTermForm({ ...termForm, code: e.target.value })
            }
            placeholder="مانند 4051"
            required
            maxLength={4}
          />

          <Input
            label="عنوان ترم"
            value={termForm.title}
            onChange={(e) =>
              setTermForm({ ...termForm, title: e.target.value })
            }
            placeholder="نیمسال اول ۱۴۰۵"
            required
          />

          <Input
            label="تاریخ شروع"
            type="date"
            value={termForm.startDate}
            onChange={(e) =>
              setTermForm({ ...termForm, startDate: e.target.value })
            }
            required
          />

          <Input
            label="تاریخ پایان"
            type="date"
            value={termForm.endDate}
            onChange={(e) =>
              setTermForm({ ...termForm, endDate: e.target.value })
            }
            required
          />
        </div>

        <div className="admin-form-actions">
          <ActionButton type="submit" disabled={busy}>
            {editingId ? "ذخیره تغییرات" : "ایجاد ترم"}
          </ActionButton>

          {editingId && (
            <ActionButton variant="secondary" onClick={resetForms}>
              انصراف
            </ActionButton>
          )}
        </div>
      </form>

      <div className="admin-list">
        <h3>ترم‌های ثبت‌شده</h3>

        {terms.length === 0 ? (
          <EmptyState>هنوز ترمی ثبت نشده است.</EmptyState>
        ) : (
          terms.map((term) => (
            <div className="admin-item" key={term.id}>
              <div className="admin-item-info">
                <strong>{term.title}</strong>
                <span>کد: {term.code}</span>
                <span>
                  {term.startDate?.slice(0, 10)} تا{" "}
                  {term.endDate?.slice(0, 10)}
                </span>
                <span className={isActive(term) ? "status-active" : ""}>
                  {isActive(term) ? "ترم فعال" : "غیرفعال"}
                </span>
              </div>

              <div className="admin-item-actions">
                {!isActive(term) && (
                  <ActionButton
                    variant="success"
                    onClick={() => activateTerm(term.id)}
                    disabled={busy}
                  >
                    فعال‌سازی
                  </ActionButton>
                )}

                <ActionButton
                  variant="secondary"
                  onClick={() => editTerm(term)}
                >
                  ویرایش
                </ActionButton>

                <ActionButton
                  variant="danger"
                  onClick={() => deleteTerm(term.id)}
                  disabled={busy}
                >
                  حذف
                </ActionButton>
              </div>
            </div>
          ))
        )}
      </div>
    </>
  );

  const renderCourses = () => (
    <>
      <form className="admin-form" onSubmit={saveCourse}>
        <h3>{editingId ? "ویرایش درس" : "افزودن درس جدید"}</h3>

        <div className="admin-form-grid">
          <Input
            label="کد درس"
            value={courseForm.code}
            onChange={(e) =>
              setCourseForm({ ...courseForm, code: e.target.value })
            }
            required
            disabled={!!editingId}
          />

          <Input
            label="نام درس"
            value={courseForm.name}
            onChange={(e) =>
              setCourseForm({ ...courseForm, name: e.target.value })
            }
            required
          />

          <Input
            label="تعداد واحد"
            type="number"
            min="1"
            max="10"
            value={courseForm.credits}
            onChange={(e) =>
              setCourseForm({ ...courseForm, credits: e.target.value })
            }
            required
          />

          <Select
            label="نوع درس"
            value={courseForm.type}
            onChange={(e) =>
              setCourseForm({
                ...courseForm,
                type: Number(e.target.value),
              })
            }
          >
            <option value={0}>نظری</option>
            <option value={1}>عملی</option>
            <option value={2}>نظری - عملی</option>
          </Select>
        </div>

        <div className="admin-form-actions">
          <ActionButton
            type="submit"
            disabled={busy || !activeTermId}
          >
            {editingId ? "ذخیره تغییرات" : "افزودن درس"}
          </ActionButton>

          {editingId && (
            <ActionButton variant="secondary" onClick={resetForms}>
              انصراف
            </ActionButton>
          )}
        </div>
      </form>

      <div className="admin-list">
        <h3>دروس ترم انتخاب‌شده</h3>

        {courses.length === 0 ? (
          <EmptyState>درسی برای این ترم ثبت نشده است.</EmptyState>
        ) : (
          courses.map((course) => (
            <div className="admin-item" key={course.id}>
              <div className="admin-item-info">
                <strong>{course.name}</strong>
                <span>کد: {course.code}</span>
                <span>{course.credits} واحد</span>
                <span>
                  {["نظری", "عملی", "نظری - عملی"][course.type] ||
                    "نامشخص"}
                </span>
              </div>

              <div className="admin-item-actions">
                <ActionButton
                  variant="secondary"
                  onClick={() => editCourse(course)}
                >
                  ویرایش
                </ActionButton>

                <ActionButton
                  variant="danger"
                  onClick={() => deleteCourse(course.id)}
                  disabled={busy}
                >
                  حذف
                </ActionButton>
              </div>
            </div>
          ))
        )}
      </div>
    </>
  );

  const renderInstructors = () => (
    <>
      <form className="admin-form" onSubmit={saveInstructor}>
        <h3>{editingId ? "ویرایش استاد" : "افزودن استاد جدید"}</h3>

        <div className="admin-form-grid">
          <Input
            label="نام"
            value={instructorForm.firstName}
            onChange={(e) =>
              setInstructorForm({
                ...instructorForm,
                firstName: e.target.value,
              })
            }
            required
          />

          <Input
            label="نام خانوادگی"
            value={instructorForm.lastName}
            onChange={(e) =>
              setInstructorForm({
                ...instructorForm,
                lastName: e.target.value,
              })
            }
            required
          />

          <Input
            label="کد پرسنلی"
            value={instructorForm.personnelCode}
            onChange={(e) =>
              setInstructorForm({
                ...instructorForm,
                personnelCode: e.target.value,
              })
            }
          />

          <Input
            label="شماره تماس"
            value={instructorForm.phoneNumber}
            onChange={(e) =>
              setInstructorForm({
                ...instructorForm,
                phoneNumber: e.target.value,
              })
            }
          />
        </div>

        <div className="admin-form-actions">
          <ActionButton type="submit" disabled={busy}>
            {editingId ? "ذخیره تغییرات" : "افزودن استاد"}
          </ActionButton>

          {editingId && (
            <ActionButton variant="secondary" onClick={resetForms}>
              انصراف
            </ActionButton>
          )}
        </div>
      </form>

      <div className="admin-list">
        <h3>فهرست استادان</h3>

        {instructors.length === 0 ? (
          <EmptyState>استادی ثبت نشده است.</EmptyState>
        ) : (
          instructors.map((instructor) => (
            <div className="admin-item" key={instructor.id}>
              <div className="admin-item-info">
                <strong>{instructorName(instructor)}</strong>
                <span>
                  کد پرسنلی: {instructor.personnelCode || "—"}
                </span>
                <span>
                  تماس: {instructor.phoneNumber || "—"}
                </span>
              </div>

              <div className="admin-item-actions">
                <ActionButton
                  variant="secondary"
                  onClick={() => editInstructor(instructor)}
                >
                  ویرایش
                </ActionButton>

                <ActionButton
                  variant="danger"
                  onClick={() => deleteInstructor(instructor.id)}
                  disabled={busy}
                >
                  حذف
                </ActionButton>
              </div>
            </div>
          ))
        )}
      </div>
    </>
  );

  const renderGroups = () => (
    <>
      <div className="admin-form">
        <h3>انتخاب درس</h3>

        <Select
          label="درس موردنظر"
          value={selectedCourseId}
          onChange={(e) => {
            setSelectedCourseId(e.target.value);
            setSelectedGroupId("");
            resetForms();
          }}
        >
          <option value="">انتخاب درس</option>

          {courses.map((course) => (
            <option key={course.id} value={course.id}>
              {course.code} - {course.name}
            </option>
          ))}
        </Select>
      </div>

      <form className="admin-form" onSubmit={saveGroup}>
        <h3>{editingId ? "ویرایش گروه" : "افزودن گروه درسی"}</h3>

        <div className="admin-form-grid">
          <Input
            label="شماره گروه"
            type="number"
            min="1"
            value={groupForm.groupNumber}
            onChange={(e) =>
              setGroupForm({
                ...groupForm,
                groupNumber: e.target.value,
              })
            }
            required
          />

          <Input
            label="ظرفیت"
            type="number"
            min="1"
            value={groupForm.capacity}
            onChange={(e) =>
              setGroupForm({
                ...groupForm,
                capacity: e.target.value,
              })
            }
            required
          />
        </div>

        <div className="admin-form-actions">
          <ActionButton
            type="submit"
            disabled={busy || !selectedCourseId}
          >
            {editingId ? "ذخیره تغییرات" : "افزودن گروه"}
          </ActionButton>

          {editingId && (
            <ActionButton variant="secondary" onClick={resetForms}>
              انصراف
            </ActionButton>
          )}
        </div>
      </form>

      <div className="admin-list">
        <h3>گروه‌های درس</h3>

        {groups.length === 0 ? (
          <EmptyState>برای این درس گروهی ثبت نشده است.</EmptyState>
        ) : (
          groups.map((group) => (
            <div className="admin-item admin-item-column" key={group.id}>
              <div className="admin-item-info">
                <strong>گروه {group.groupNumber}</strong>
                <span>ظرفیت: {group.capacity}</span>
                <span>استاد: {instructorName(group.instructor)}</span>
              </div>

              <div className="admin-inline-control">
                <select
                  className="admin-input"
                  value={group.instructorId || ""}
                  onChange={(e) =>
                    assignInstructor(group.id, e.target.value)
                  }
                  disabled={busy}
                >
                  <option value="">بدون استاد</option>

                  {instructors.map((instructor) => (
                    <option key={instructor.id} value={instructor.id}>
                      {instructorName(instructor)}
                    </option>
                  ))}
                </select>

                <ActionButton
                  variant="secondary"
                  onClick={() => {
                    setSelectedGroupId(group.id);
                    setActiveTab("meetings");
                    resetForms();
                  }}
                >
                  جلسات
                </ActionButton>

                <ActionButton
                  variant="secondary"
                  onClick={() => editGroup(group)}
                >
                  ویرایش
                </ActionButton>

                <ActionButton
                  variant="danger"
                  onClick={() => deleteGroup(group.id)}
                  disabled={busy}
                >
                  حذف
                </ActionButton>
              </div>
            </div>
          ))
        )}
      </div>
    </>
  );

  const renderMeetings = () => (
    <>
      <div className="admin-form">
        <h3>انتخاب گروه درسی</h3>

        <Select
          label="گروه"
          value={selectedGroupId}
          onChange={(e) => {
            setSelectedGroupId(e.target.value);
            resetForms();
          }}
        >
          <option value="">انتخاب گروه</option>

          {groups.map((group) => (
            <option key={group.id} value={group.id}>
              گروه {group.groupNumber}
            </option>
          ))}
        </Select>
      </div>

      <form className="admin-form" onSubmit={saveMeeting}>
        <h3>{editingId ? "ویرایش جلسه" : "افزودن جلسه کلاسی"}</h3>

        <div className="admin-form-grid">
          <Select
            label="روز هفته"
            value={meetingForm.dayOfWeek}
            onChange={(e) =>
              setMeetingForm({
                ...meetingForm,
                dayOfWeek: Number(e.target.value),
              })
            }
          >
            {DAYS.map((day, index) => (
              <option key={day} value={index}>
                {day}
              </option>
            ))}
          </Select>

          <Input
            label="ساعت شروع"
            type="time"
            value={meetingForm.startTime}
            onChange={(e) =>
              setMeetingForm({
                ...meetingForm,
                startTime: e.target.value,
              })
            }
            required
          />

          <Input
            label="ساعت پایان"
            type="time"
            value={meetingForm.endTime}
            onChange={(e) =>
              setMeetingForm({
                ...meetingForm,
                endTime: e.target.value,
              })
            }
            required
          />
        </div>

        <div className="admin-form-actions">
          <ActionButton
            type="submit"
            disabled={busy || !selectedGroupId}
          >
            {editingId ? "ذخیره تغییرات" : "افزودن جلسه"}
          </ActionButton>

          {editingId && (
            <ActionButton variant="secondary" onClick={resetForms}>
              انصراف
            </ActionButton>
          )}
        </div>
      </form>

      <div className="admin-list">
        <h3>جلسات ثبت‌شده</h3>

        {meetings.length === 0 ? (
          <EmptyState>جلسه‌ای برای این گروه ثبت نشده است.</EmptyState>
        ) : (
          meetings.map((meeting) => (
            <div className="admin-item" key={meeting.id}>
              <div className="admin-item-info">
                <strong>{getDayName(meeting.dayOfWeek)}</strong>
                <span>
                  {meeting.startTime?.slice(0, 5)} تا{" "}
                  {meeting.endTime?.slice(0, 5)}
                </span>
              </div>

              <div className="admin-item-actions">
                <ActionButton
                  variant="secondary"
                  onClick={() => editMeeting(meeting)}
                >
                  ویرایش
                </ActionButton>

                <ActionButton
                  variant="danger"
                  onClick={() => deleteMeeting(meeting.id)}
                  disabled={busy}
                >
                  حذف
                </ActionButton>
              </div>
            </div>
          ))
        )}
      </div>
    </>
  );

  const renderRelations = () => (
    <>
      <div className="admin-form">
        <h3>انتخاب درس اصلی</h3>

        <Select
          label="درس"
          value={selectedCourseId}
          onChange={(e) => {
            setSelectedCourseId(e.target.value);
            setRelationForm(EMPTY_RELATION);
            setEditingId(null);
          }}
        >
          <option value="">انتخاب درس</option>

          {courses.map((course) => (
            <option key={course.id} value={course.id}>
              {course.code} - {course.name}
            </option>
          ))}
        </Select>
      </div>

      <form className="admin-form" onSubmit={saveRelation}>
        <h3>افزودن رابطه بین دروس</h3>

        <div className="admin-form-grid">
          <Select
            label="درس مرتبط"
            value={relationForm.relatedCourseId}
            onChange={(e) =>
              setRelationForm({
                ...relationForm,
                relatedCourseId: e.target.value,
              })
            }
            required
          >
            <option value="">انتخاب درس مرتبط</option>

            {allCourses
              .filter((course) => course.id !== selectedCourseId)
              .map((course) => {
                const term = getCourseTerm(course);

                return (
                  <option key={course.id} value={course.id}>
                    {course.code} - {course.name}
                    {" | "}
                    {term?.code || "ترم نامشخص"}
                  </option>
                );
              })}
          </Select>

          <Select
            label="نوع رابطه"
            value={relationForm.type}
            onChange={(e) =>
              setRelationForm({
                ...relationForm,
                type: Number(e.target.value),
              })
            }
          >
            <option value={0}>پیش‌نیاز</option>
            <option value={1}>هم‌نیاز</option>
          </Select>
        </div>

        <div className="admin-form-actions">
          <ActionButton
            type="submit"
            disabled={
              busy ||
              !selectedCourseId ||
              !relationForm.relatedCourseId
            }
          >
            ثبت رابطه
          </ActionButton>
        </div>

        <p className="admin-help-text">
          درس اصلی از ترم انتخاب‌شده است؛ درس مرتبط می‌تواند از هر ترم
          ثبت‌شده‌ای انتخاب شود.
        </p>
      </form>

      <div className="admin-list">
        <h3>روابط ثبت‌شده</h3>

        {!selectedCourseId ? (
          <EmptyState>ابتدا درس اصلی را انتخاب کن.</EmptyState>
        ) : relations.length === 0 ? (
          <EmptyState>رابطه‌ای برای این درس ثبت نشده است.</EmptyState>
        ) : (
          relations.map((relation) => {
            const relatedCourse =
              allCourses.find(
                (course) => course.id === relation.relatedCourseId
              ) || relation.relatedCourse;

            const relatedTerm = getCourseTerm(relatedCourse);

            const isPrerequisite =
              relation.type === 0 ||
              relation.type === "Prerequisite";

            return (
              <div className="admin-item" key={relation.id}>
                <div className="admin-item-info">
                  <strong>
                    {relatedCourse?.name ||
                      relation.relatedCourseName ||
                      "درس مرتبط"}
                  </strong>

                  <span>
                    کد درس:{" "}
                    {relatedCourse?.code ||
                      relation.relatedCourseCode ||
                      "—"}
                  </span>

                  <span>
                    ترم:{" "}
                    {relatedTerm?.code ||
                      relation.relatedTermCode ||
                      "—"}
                  </span>

                  <span>
                    {isPrerequisite ? "پیش‌نیاز" : "هم‌نیاز"}
                  </span>
                </div>

                <ActionButton
                  variant="danger"
                  onClick={() => deleteRelation(relation.id)}
                  disabled={busy}
                >
                  حذف رابطه
                </ActionButton>
              </div>
            );
          })
        )}
      </div>
    </>
  );

  const renderContent = () => {
    switch (activeTab) {
      case "terms":
        return renderTerms();

      case "courses":
        return renderCourses();

      case "instructors":
        return renderInstructors();

      case "groups":
        return renderGroups();

      case "meetings":
        return renderMeetings();

      case "relations":
        return renderRelations();

      default:
        return null;
    }
  };

  if (loading) {
    return (
      <div className="admin-loading">
        در حال دریافت اطلاعات...
      </div>
    );
  }

  return (
    <div className="admin-page" dir="rtl">
      <header className="admin-header">
        <div>
          <div className="admin-brand">Smart Planner</div>
          <h1>پنل مدیریت</h1>
          <p>مدیریت اطلاعات آموزشی و ارائه دروس</p>
        </div>

        <a className="admin-back-link" href="/">
          بازگشت به صفحه دانشجو
        </a>
      </header>

      <main className="admin-container">
        <section className="admin-overview">
          <div>
            <span>ترم فعال</span>
            <strong>
              {activeTerm?.title || "ترمی فعال نیست"}
            </strong>
          </div>

          <div>
            <span>تعداد دروس</span>
            <strong>{courses.length}</strong>
          </div>

          <div>
            <span>تعداد استادان</span>
            <strong>{instructors.length}</strong>
          </div>
        </section>

        {error && (
          <div className="admin-alert error">
            {error}
            <button onClick={() => setError("")}>×</button>
          </div>
        )}

        {success && (
          <div className="admin-alert success">
            {success}
            <button onClick={() => setSuccess("")}>×</button>
          </div>
        )}

        <div className="admin-layout">
          <aside className="admin-sidebar">
            <h3>بخش‌های مدیریت</h3>

            {TABS.map((tab) => (
              <button
                key={tab.id}
                className={`admin-nav-item ${
                  activeTab === tab.id ? "active" : ""
                }`}
                onClick={() => {
                  setActiveTab(tab.id);
                  resetForms();
                }}
              >
                {tab.label}
              </button>
            ))}
          </aside>

          <section className="admin-content">
            <div className="admin-content-header">
              <div>
                <h2>
                  {TABS.find((tab) => tab.id === activeTab)?.label}
                </h2>

                <p>
                  اطلاعات این بخش را مشاهده و مدیریت کن.
                </p>
              </div>

              {activeTab !== "terms" &&
                activeTab !== "instructors" && (
                  <select
                    className="admin-input admin-term-select"
                    value={activeTermId}
                    onChange={(e) => {
                      setActiveTermId(e.target.value);
                      setSelectedCourseId("");
                      setSelectedGroupId("");
                      resetForms();
                    }}
                  >
                    <option value="">انتخاب ترم</option>

                    {terms.map((term) => (
                      <option key={term.id} value={term.id}>
                        {term.title}
                      </option>
                    ))}
                  </select>
                )}
            </div>

            {renderContent()}
          </section>
        </div>

        <footer className="admin-footer">
          Smart Planner — پنل مدیریت آموزشی
        </footer>
      </main>
    </div>
  );
}

export default AdminPanel;
