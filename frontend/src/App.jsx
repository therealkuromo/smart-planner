import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { toPng } from "html-to-image";
import { jsPDF } from "jspdf";
import "./App.css";

const API = import.meta.env.VITE_API_URL || "http://localhost:5013";
const UNIVERSITY_ID = "bd158b9c-7ad1-4ee8-972b-8881a7dc42c1";
const ACADEMIC_PROGRAM_ID = "0987b44e-1fd8-4c02-8552-bd1897fc5e95";

const days = [
  { value: 0, label: "شنبه" },
  { value: 1, label: "یکشنبه" },
  { value: 2, label: "دوشنبه" },
  { value: 3, label: "سه‌شنبه" },
  { value: 4, label: "چهارشنبه" },
  { value: 5, label: "پنجشنبه" },
];

const dayMap = {
  Saturday: 0,
  Sunday: 1,
  Monday: 2,
  Tuesday: 3,
  Wednesday: 4,
  Thursday: 5,
  Friday: 6,
};

const dayNames = {
  Saturday: "شنبه",
  Sunday: "یکشنبه",
  Monday: "دوشنبه",
  Tuesday: "سه‌شنبه",
  Wednesday: "چهارشنبه",
  Thursday: "پنجشنبه",
  Friday: "جمعه",
};

const timeSlots = [
  { startTime: "08:00:00", endTime: "10:00:00", label: "۸ تا ۱۰" },
  { startTime: "10:00:00", endTime: "12:00:00", label: "۱۰ تا ۱۲" },
  { startTime: "13:00:00", endTime: "15:00:00", label: "۱۳ تا ۱۵" },
  { startTime: "15:00:00", endTime: "17:00:00", label: "۱۵ تا ۱۷" },
  { startTime: "17:00:00", endTime: "19:00:00", label: "۱۷ تا ۱۹" },
];

function createStudentId() {
  const existingId = localStorage.getItem("smartPlannerStudentId");

  if (existingId) return existingId;

  const newId = crypto.randomUUID();
  localStorage.setItem("smartPlannerStudentId", newId);

  return newId;
}

function normalizeDay(day) {
  if (typeof day === "number") return day;

  if (typeof day === "string") {
    if (dayMap[day] !== undefined) return dayMap[day];

    const numericDay = Number(day);
    if (!Number.isNaN(numericDay)) return numericDay;
  }

  return -1;
}

function formatTime(time) {
  if (!time) return "--:--";
  return String(time).slice(0, 5);
}

function getPlanGroupSelection(plan) {
  return Object.fromEntries(
    (plan?.courses || []).map((course) => [course.courseId, course.groupId]),
  );
}

function App() {
  const [studentId] = useState(() => createStudentId());

  const [term, setTerm] = useState(null);
  const [courses, setCourses] = useState([]);
  const [courseSearch, setCourseSearch] = useState("");
  const [groupsByCourse, setGroupsByCourse] = useState({});

  const [selectedCourses, setSelectedCourses] = useState([]);
  const [passedCourses, setPassedCourses] = useState([]);
  const [courseRequirements, setCourseRequirements] = useState({});
  const [preferredGroups, setPreferredGroups] = useState({});
  const exportRef = useRef(null);
  const [exporting, setExporting] = useState(false);
  const [minCredits, setMinCredits] = useState(12);
  const [maxCredits, setMaxCredits] = useState(20);

  const [preferredDays, setPreferredDays] = useState([0, 1, 2, 3, 4]);
  const [preferredTimes, setPreferredTimes] = useState(() => timeSlots.map(({ startTime, endTime }) => ({ startTime, endTime })));

  const [plans, setPlans] = useState([]);
  const [selectedPlan, setSelectedPlan] = useState(0);
  const [editableGroups, setEditableGroups] = useState({});
  const [validationResult, setValidationResult] = useState(null);

  const [planStatus, setPlanStatus] = useState(null);
  const [lastSaved, setLastSaved] = useState(null);

  const [loading, setLoading] = useState(true);
  const [generating, setGenerating] = useState(false);
  const [validating, setValidating] = useState(false);
  const [saving, setSaving] = useState(false);
  const [confirming, setConfirming] = useState(false);

  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");

  const isConfirmed = planStatus === "Selected";

  const apiRequest = useCallback(async (path, options = {}) => {
    const response = await fetch(`${API}${path}`, {
      ...options,
      headers: {
        ...(options.body ? { "Content-Type": "application/json" } : {}),
        ...options.headers,
      },
    });

    const responseText = await response.text();

    const data = (() => {
      try {
        return responseText ? JSON.parse(responseText) : {};
      } catch {
        return { message: responseText };
      }
    })();

    if (!response.ok) {
      throw new Error(
        data.message ||
          data.title ||
          `خطا در ارتباط با سرور: ${response.status}`,
      );
    }

    return data;
  }, []);

  const apiGet = useCallback((path) => apiRequest(path), [apiRequest]);

  const restoreSavedPlan = useCallback(
    async (activeTerm, loadedGroups) => {
      try {
        const saved = await apiGet(`/api/planner/saved/${studentId}`);

        if (!saved?.success || saved.academicTermId !== activeTerm.id) {
          return;
        }

        const restoredCourses = (saved.courses || []).map((course) => {
          const availableGroups = loadedGroups[course.courseId] || [];
          const selectedGroup = availableGroups.find(
            (group) => group.id === course.groupId,
          );

          return {
            courseId: course.courseId,
            code: course.courseCode,
            name: course.courseName,
            credits: course.credits,
            groupId: course.groupId,
            groupNumber: course.groupNumber,
            instructorName:
              selectedGroup?.instructor?.fullName || course.instructorName,
          };
        });

        const totalCredits = restoredCourses.reduce(
          (sum, course) => sum + course.credits,
          0,
        );

        const restoredPlan = {
          rank: 1,
          totalCredits,
          score: 0,
          courses: restoredCourses,
          meetings: [],
        };

        setPlans([restoredPlan]);
        setSelectedPlan(0);
        setEditableGroups(getPlanGroupSelection(restoredPlan));

        setSelectedCourses(restoredCourses.map((course) => course.courseId));

        setPassedCourses(saved.passedCourseIds || []);
        setMinCredits(saved.minCredits);
        setMaxCredits(saved.maxCredits);

        setPlanStatus(saved.status);
        setLastSaved(saved.updatedAt || saved.createdAt);

        setNotice(
          saved.status === "Selected"
            ? "برنامه تأییدشده شما بازیابی شد."
            : "پیش‌نویس ذخیره‌شده شما بازیابی شد.",
        );
      } catch (err) {
        if (!String(err.message).includes("404")) {
          console.error("Restore plan:", err);
        }
      }
    },
    [apiGet, studentId],
  );

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setError("");
      const activeTerm = await apiGet("/api/academic-terms/active");
      if (!activeTerm?.id) throw new Error("نیمسال فعالی در سامانه تعریف نشده است.");
      setTerm(activeTerm);
      const [programCoursesResponse, offeringsResponse, instructorsResponse] = await Promise.all([
        apiGet("/api/program-courses?academicProgramId=" + ACADEMIC_PROGRAM_ID + "&isActive=true"),
        apiGet("/api/term-course-offerings?academicTermId=" + activeTerm.id + "&academicProgramId=" + ACADEMIC_PROGRAM_ID + "&isActive=true"),
        apiGet("/api/instructors?universityId=" + UNIVERSITY_ID).catch(() => []),
      ]);
      const programCourses = Array.isArray(programCoursesResponse) ? programCoursesResponse : [];
      const offerings = Array.isArray(offeringsResponse) ? offeringsResponse : [];
      const instructors = Array.isArray(instructorsResponse) ? instructorsResponse : [];
      const instructorById = Object.fromEntries(instructors.map((item) => [item.id, item]));
      const currentCourses = offerings.map((offering) => {
        const pc = offering.programCourse || programCourses.find((item) => item.id === offering.programCourseId) || {};
        const catalog = pc.catalogCourse || pc.catalog || {};
        return {
          id: pc.id || offering.programCourseId,
          code: pc.localCode || pc.code || "",
          name: offering.courseTitle || offering.catalogTitle || pc.catalogTitle || catalog.title || pc.name || pc.title || "درس بدون عنوان",
          credits: pc.credits ?? 0,
          type: pc.type,
          isMandatory: pc.isMandatory,
          offeringId: offering.id,
          termCourseOfferingId: offering.id,
          relations: (pc.relations || []).map((relation) => ({
            id: relation.relatedProgramCourseId,
            type: relation.type,
            code: relation.relatedCourse?.localCode || "",
            name: relation.relatedCourse?.title || "درس مرتبط",
            credits: relation.relatedCourse?.credits ?? 0,
          })),
        };
      }).filter((course) => course.id && course.offeringId);
      setCourses(currentCourses);
      const groupResults = await Promise.all(currentCourses.map(async (course) => {
        try {
          const response = await apiGet("/api/term-course-offerings/" + course.offeringId + "/groups");
          const rawGroups = Array.isArray(response) ? response : [];
          const normalizedGroups = await Promise.all(rawGroups.map(async (group) => {
            let meetings = Array.isArray(group.meetings) ? group.meetings : [];
            if (!meetings.length && group.id) {
              try {
                const meetingResponse = await apiGet("/api/term-course-offerings/" + course.offeringId + "/groups/" + group.id + "/meetings");
                meetings = Array.isArray(meetingResponse) ? meetingResponse : [];
              } catch { meetings = []; }
            }
            const instructor = group.instructor || instructorById[group.instructorId] || null;
            const instructorName = instructor?.fullName || [instructor?.firstName, instructor?.lastName].filter(Boolean).join(" ") || group.instructorName || "مدرس تعیین نشده";
            return { ...group, groupNumber: group.groupNumber ?? group.number ?? "—", capacity: group.capacity ?? 0, instructor: { ...(instructor || {}), fullName: instructorName }, meetings };
          }));
          return [course.id, normalizedGroups];
        } catch { return [course.id, []]; }
      }));
      const loadedGroups = Object.fromEntries(groupResults);
      setGroupsByCourse(loadedGroups);
      await restoreSavedPlan(activeTerm, loadedGroups);
    } catch (err) {
      setError(err.message || "ارتباط با سرور برقرار نشد.");
    } finally { setLoading(false); }
  }, [apiGet, restoreSavedPlan]);

  useEffect(() => {
    const timerId = window.setTimeout(() => {
      void loadData();
    }, 0);

    return () => {
      window.clearTimeout(timerId);
    };
  }, [loadData]);

  useEffect(() => {
    setCourseRequirements(Object.fromEntries(
      courses.map((course) => [course.id, course.relations || []]),
    ));
  }, [courses]);

  function togglePassedCourse(courseId) {
    if (isConfirmed) return;

    setPassedCourses((current) =>
      current.includes(courseId)
        ? current.filter((id) => id !== courseId)
        : [...current, courseId],
    );

    setValidationResult(null);
    setPlanStatus("Draft");
  }

  function toggleCourse(courseId) {
    if (isConfirmed) return;

    const isSelected = selectedCourses.includes(courseId);

    if (isSelected) {
      setSelectedCourses((current) => current.filter((id) => id !== courseId));

      const next = { ...preferredGroups };

      (groupsByCourse[courseId] || []).forEach((group) => {
        delete next[group.id];
      });

      setPreferredGroups(next);
    } else {
      setSelectedCourses((current) => [...current, courseId]);
    }

    setPlans([]);
    setEditableGroups({});
    setValidationResult(null);
    setPlanStatus(null);
    setNotice("");
  }

  function toggleDay(day) {
    if (isConfirmed) return;

    setPreferredDays((current) =>
      current.includes(day)
        ? current.filter((item) => item !== day)
        : [...current, day],
    );
  }

  function toggleTime(slot) {
    if (isConfirmed) return;

    setPreferredTimes((current) =>
      current.some((item) => item.startTime === slot.startTime)
        ? current.filter((item) => item.startTime !== slot.startTime)
        : [
            ...current,
            {
              startTime: slot.startTime,
              endTime: slot.endTime,
            },
          ],
    );
  }

  function setGroupRating(groupId, rating) {
    if (isConfirmed) return;

    setPreferredGroups((current) => {
      const next = { ...current };

      if (next[groupId] === rating) {
        delete next[groupId];
      } else {
        next[groupId] = rating;
      }

      return next;
    });
  }

  function changePlanGroup(courseId, groupId) {
    if (isConfirmed) return;

    setEditableGroups((current) => ({
      ...current,
      [courseId]: groupId,
    }));

    setValidationResult(null);
    setPlanStatus("Draft");
    setNotice("");
  }

  function choosePlan(index) {
    if (isConfirmed) return;

    setSelectedPlan(index);
    setEditableGroups(getPlanGroupSelection(plans[index]));
    setValidationResult(null);
    setPlanStatus(null);
    setNotice("");
  }

  const filteredCourses = useMemo(() => {
    const query = courseSearch.trim().toLocaleLowerCase("fa");
    if (!query) return courses;
    return courses.filter((course) =>
      [course.code, course.name].some((value) =>
        String(value || "").toLocaleLowerCase("fa").includes(query),
      ),
    );
  }, [courses, courseSearch]);
  const preferredGroupList = useMemo(() => {
    return Object.entries(preferredGroups).map(([groupId, rating]) => ({
      groupId,
      rating,
    }));
  }, [preferredGroups]);

  const activePlan = plans[selectedPlan];

  const selectedPlanCourses = useMemo(() => {
    return (activePlan?.courses || []).map((course) => {
      const selectedGroupId = editableGroups[course.courseId] || course.groupId;

      const availableGroups = groupsByCourse[course.courseId] || [];

      const selectedGroup = availableGroups.find(
        (group) => group.id === selectedGroupId,
      );

      return {
        ...course,
        selectedGroupId,
        selectedGroup,
      };
    });
  }, [activePlan, editableGroups, groupsByCourse]);

  const weeklyMeetings = useMemo(() => {
    return selectedPlanCourses.flatMap((course) => {
      const group = course.selectedGroup;

      if (group?.meetings?.length) {
        return group.meetings.map((meeting) => ({
          meetingId: meeting.id,
          courseId: course.courseId,
          courseName: course.name,
          dayOfWeek: normalizeDay(meeting.dayOfWeek),
          startTime: meeting.startTime,
          endTime: meeting.endTime,
        }));
      }

      return (activePlan?.meetings || [])
        .filter((meeting) => meeting.groupId === course.selectedGroupId)
        .map((meeting) => ({
          ...meeting,
          courseId: course.courseId,
          courseName: course.name,
          dayOfWeek: normalizeDay(meeting.dayOfWeek),
        }));
    });
  }, [activePlan, selectedPlanCourses]);

  const totalSelectedCredits = selectedCourses.reduce(
    (sum, id) =>
      sum + (courses.find((course) => course.id === id)?.credits || 0),
    0,
  );

  const selectedPlanCredits = selectedPlanCourses.reduce(
    (sum, course) => sum + course.credits,
    0,
  );

  function buildPlanRequest() {
    const selectedGroups = selectedPlanCourses.map((course) => ({
      courseId: course.courseId,
      groupId: course.selectedGroupId,
    }));

    return {
      studentId,
      academicTermId: term.id,
      academicProgramId: ACADEMIC_PROGRAM_ID,
      selectedCourseIds: selectedPlanCourses.map((course) => course.courseId),
      selectedGroups,
      passedCourseIds: passedCourses,
      minCredits: Number(minCredits),
      maxCredits: Number(maxCredits),
    };
  }

  async function generatePlans(event) {
    event.preventDefault();

    if (isConfirmed) {
      setError("برنامه تأییدشده قابل تغییر نیست.");
      return;
    }

    if (selectedCourses.length === 0) {
      setError("حداقل یک درس انتخاب کن.");
      return;
    }

    if (Number(minCredits) > Number(maxCredits)) {
      setError("حداقل واحد نمی‌تواند بیشتر از حداکثر واحد باشد.");
      return;
    }

    if (Number(minCredits) < 1 || Number(maxCredits) > 30) {
      setError("محدوده واحد باید بین ۱ تا ۳۰ باشد.");
      return;
    }

    try {
      setGenerating(true);
      setError("");
      setNotice("");
      setPlans([]);
      setValidationResult(null);
      setPlanStatus(null);

      const data = await apiRequest("/api/planner/generate", {
        method: "POST",
        body: JSON.stringify({
          academicTermId: term.id,
          academicProgramId: ACADEMIC_PROGRAM_ID,
          selectedCourseIds: selectedCourses,
          passedCourseIds: passedCourses,
          minCredits: Number(minCredits),
          maxCredits: Number(maxCredits),
          preferredGroups: preferredGroupList,
          preferredDays,
          preferredTimeSlots: preferredTimes,
        }),
      });

      if (!data.success) {
        throw new Error(data.message || "تولید برنامه با خطا مواجه شد.");
      }

      const generatedPlans = data.plans || [];

      if (generatedPlans.length === 0) {
        throw new Error("هیچ برنامه معتبری پیدا نشد.");
      }

      setPlans(generatedPlans);
      setSelectedPlan(0);
      setEditableGroups(getPlanGroupSelection(generatedPlans[0]));
      setValidationResult(null);

      setNotice("برنامه‌های پیشنهادی با موفقیت تولید شدند.");
    } catch (err) {
      setError(err.message || "خطا در تولید برنامه.");
    } finally {
      setGenerating(false);
    }
  }

  async function validatePlan() {
    if (!activePlan || selectedPlanCourses.length === 0) {
      setError("ابتدا یک برنامه پیشنهادی انتخاب کن.");
      return;
    }

    if (
      selectedPlanCourses.some(
        (course) => !course.courseId || !course.selectedGroupId,
      )
    ) {
      setValidationResult({
        valid: false,
        message: "برای تمام درس‌ها باید یک گروه انتخاب شود.",
      });
      return;
    }

    try {
      setValidating(true);
      setError("");
      setNotice("");
      setValidationResult(null);

      const data = await apiRequest("/api/planner/validate", {
        method: "POST",
        body: JSON.stringify({
          academicTermId: term.id,
          academicProgramId: ACADEMIC_PROGRAM_ID,
          selectedCourseIds: selectedPlanCourses.map(
            (course) => course.courseId,
          ),
          selectedGroups: selectedPlanCourses.map((course) => ({
            courseId: course.courseId,
            groupId: course.selectedGroupId,
          })),
          passedCourseIds: passedCourses,
          minCredits: Number(minCredits),
          maxCredits: Number(maxCredits),
        }),
      });

      setValidationResult({
        valid: data.isValid === true,
        message: data.message || "نتیجه اعتبارسنجی دریافت شد.",
        totalCredits: data.totalCredits,
      });
    } catch (err) {
      setValidationResult({
        valid: false,
        message: err.message || "اعتبارسنجی با خطا مواجه شد.",
      });
    } finally {
      setValidating(false);
    }
  }

  async function saveDraft() {
    if (!activePlan || selectedPlanCourses.length === 0) {
      setError("ابتدا یک برنامه پیشنهادی انتخاب کن.");
      return;
    }

    try {
      setSaving(true);
      setError("");
      setNotice("");

      const data = await apiRequest("/api/planner/draft", {
        method: "POST",
        body: JSON.stringify(buildPlanRequest()),
      });

      setPlanStatus(data.status || "Draft");
      setLastSaved(new Date().toISOString());

      setNotice(data.message || "پیش‌نویس برنامه ذخیره شد.");
    } catch (err) {
      setError(err.message || "ذخیره برنامه با خطا مواجه شد.");
    } finally {
      setSaving(false);
    }
  }

  async function confirmPlan() {
    if (!activePlan) {
      setError("ابتدا یک برنامه انتخاب کن.");
      return;
    }

    if (isConfirmed) {
      setError("این برنامه قبلاً تأیید نهایی شده است.");
      return;
    }

    try {
      setConfirming(true);
      setError("");
      setNotice("");

      const validation = await apiRequest("/api/planner/validate", {
        method: "POST",
        body: JSON.stringify({
          academicTermId: term.id,
          academicProgramId: ACADEMIC_PROGRAM_ID,
          selectedCourseIds: selectedPlanCourses.map(
            (course) => course.courseId,
          ),
          selectedGroups: selectedPlanCourses.map((course) => ({
            courseId: course.courseId,
            groupId: course.selectedGroupId,
          })),
          passedCourseIds: passedCourses,
          minCredits: Number(minCredits),
          maxCredits: Number(maxCredits),
        }),
      });

      if (validation.isValid !== true) {
        throw new Error(
          validation.message || "برنامه معتبر نیست و قابل تأیید نیست.",
        );
      }

      await apiRequest("/api/planner/draft", {
        method: "POST",
        body: JSON.stringify(buildPlanRequest()),
      });

      const result = await apiRequest(`/api/planner/confirm/${studentId}`, {
        method: "POST",
      });

      setPlanStatus("Selected");
      setLastSaved(result.confirmedAt || new Date().toISOString());

      setValidationResult({
        valid: true,
        message: result.message || "برنامه با موفقیت تأیید شد.",
        totalCredits: result.totalCredits,
      });

      setNotice("برنامه انتخاب واحد شما با موفقیت تأیید نهایی شد.");
    } catch (err) {
      setError(err.message || "تأیید نهایی برنامه انجام نشد.");
    } finally {
      setConfirming(false);
    }
  }
  async function exportSchedule(format) {
    if (!isConfirmed) {
      setError("برای دریافت خروجی، ابتدا باید انتخاب واحد را تأیید کنی.");
      return;
    }

    if (!exportRef.current) {
      setError("برنامه هفتگی برای تولید خروجی آماده نیست.");
      return;
    }

    try {
      setExporting(true);
      setError("");
      setNotice("");

      const imageData = await toPng(exportRef.current, {
        pixelRatio: 2,
        backgroundColor: "#ffffff",
        cacheBust: true,
      });

      const termCode = term?.code || "term";
      const fileName = `SmartPlanner-${termCode}-Schedule`;

      if (format === "png") {
        const link = document.createElement("a");
        link.download = `${fileName}.png`;
        link.href = imageData;
        link.click();

        setNotice("تصویر برنامه هفتگی با موفقیت دریافت شد.");
      } else if (format === "pdf") {
        const pdf = new jsPDF({
          orientation: "landscape",
          unit: "mm",
          format: "a4",
        });

        const pageWidth = pdf.internal.pageSize.getWidth();
        const pageHeight = pdf.internal.pageSize.getHeight();

        const image = new Image();
        image.src = imageData;

        await new Promise((resolve, reject) => {
          image.onload = resolve;
          image.onerror = reject;
        });

        const margin = 8;
        const availableWidth = pageWidth - margin * 2;
        const availableHeight = pageHeight - margin * 2;

        const ratio = Math.min(
          availableWidth / image.width,
          availableHeight / image.height,
        );

        const width = image.width * ratio;
        const height = image.height * ratio;

        const x = (pageWidth - width) / 2;
        const y = (pageHeight - height) / 2;

        pdf.addImage(imageData, "PNG", x, y, width, height);

        pdf.save(`${fileName}.pdf`);

        setNotice("فایل PDF برنامه هفتگی با موفقیت دریافت شد.");
      }
    } catch (err) {
      console.error("Schedule export:", err);
      setError("ساخت فایل خروجی با مشکل مواجه شد. دوباره تلاش کن.");
    } finally {
      setExporting(false);
    }
  }
  if (loading) {
    return (
      <div className="loading-screen">
        <div className="loader" />
        <p>در حال دریافت اطلاعات نیمسال...</p>
      </div>
    );
  }

  return (
    <div className="app-shell" dir="rtl">
      <aside className="sidebar">
        <a href="#overview" className="sidebar-brand">
          <div className="brand-icon">SP</div>
          <div>
            <strong>Smart Planner</strong>
            <span>دستیار هوشمند تحصیلی</span>
          </div>
        </a>

        <div className="sidebar-section-label">منوی اصلی</div>

        <nav className="sidebar-nav">
          <a className="nav-item active" href="#overview">
            <span className="nav-icon">⌂</span>
            داشبورد
          </a>
          <a className="nav-item" href="#courses">
            <span className="nav-icon">▤</span>
            انتخاب دروس
          </a>
          <a className="nav-item" href="#passed-courses">
            <span className="nav-icon">✓</span>
            سوابق تحصیلی
          </a>
          <a className="nav-item" href="#groups">
            <span className="nav-icon">▦</span>
            گروه‌های درسی
          </a>
          <a className="nav-item" href="#preferences">
            <span className="nav-icon">◷</span>
            ترجیحات زمانی
          </a>
          <a className="nav-item" href="#results">
            <span className="nav-icon">✦</span>
            برنامه‌های پیشنهادی
          </a>
          <a className="nav-item" href="#timetable">
            <span className="nav-icon">▦</span>
            برنامه هفتگی
          </a>
        </nav>

        <div className="sidebar-bottom">
          <div className="sidebar-help-icon">?</div>
          <div>
            <strong>راهنمای سامانه</strong>
            <span>مراحل انتخاب واحد هوشمند</span>
          </div>
        </div>

        <div className="sidebar-footer">SMART PLANNER · 2026</div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-title">
            <span className="topbar-kicker">سامانه برنامه‌ریزی تحصیلی</span>
            <strong>داشبورد دانشجو</strong>
          </div>

          <div className="topbar-left">
            <div className="term-badge">
              <span className="status-dot" />
              <div>
                <small>نیمسال فعال</small>
                <strong>{term?.title || term?.code || "نیمسال فعال"}</strong>
              </div>
            </div>

            <div className="student-avatar">ع</div>
          </div>
        </header>

        <main className="dashboard-content">
          <section className="hero-section" id="overview">
            <div className="hero-content">
              <span className="hero-eyebrow">
                <span className="hero-eyebrow-dot" />
                انتخاب واحد هوشمند
              </span>

              <h1>این ترم، هوشمندانه برنامه‌ریزی کن.</h1>

              <p>
                درس‌ها و ترجیحاتت را مشخص کن؛ Smart Planner بهترین ترکیب‌های
                ممکن را با توجه به شرایط تحصیلی تو پیدا می‌کند.
              </p>

              <a href="#courses" className="hero-cta">
                شروع برنامه‌ریزی
                <span>←</span>
              </a>
            </div>

            <div className="hero-visual">
              <div className="hero-orbit orbit-one" />
              <div className="hero-orbit orbit-two" />
              <div className="hero-center-icon">✦</div>
              <div className="floating-card floating-card-top">
                <span className="floating-check">✓</span>
                برنامه بهینه
              </div>
              <div className="floating-card floating-card-bottom">
                <span className="floating-spark">✦</span>
                بدون تداخل زمانی
              </div>
            </div>
          </section>

          <div className="dashboard-heading">
            <div>
              <span className="page-eyebrow">نمای کلی</span>
              <h2>وضعیت برنامه‌ریزی شما</h2>
            </div>
            <span className="dashboard-term">
              {term?.code ? `کد نیمسال: ${term.code}` : "نیمسال جاری"}
            </span>
          </div>

          <section className="overview-cards">
            <div className="overview-card">
              <div className="overview-card-icon icon-blue">▤</div>
              <div className="overview-card-text">
                <span>دروس ارائه‌شده</span>
                <strong>{courses.length}</strong>
                <small>درس در نیمسال جاری</small>
              </div>
            </div>

            <div className="overview-card">
              <div className="overview-card-icon icon-purple">✓</div>
              <div className="overview-card-text">
                <span>دروس انتخاب‌شده</span>
                <strong>{selectedCourses.length}</strong>
                <small>{totalSelectedCredits} واحد انتخاب‌شده</small>
              </div>
            </div>

            <div className="overview-card">
              <div className="overview-card-icon icon-cyan">✦</div>
              <div className="overview-card-text">
                <span>برنامه‌های پیشنهادی</span>
                <strong>{plans.length}</strong>
                <small>ترکیب معتبر تولیدشده</small>
              </div>
            </div>

            <div className="overview-card">
              <div className="overview-card-icon icon-green">◷</div>
              <div className="overview-card-text">
                <span>وضعیت برنامه</span>
                <strong className="status-value">
                  {isConfirmed
                    ? "تأییدشده"
                    : planStatus
                      ? "ذخیره‌شده"
                      : "در حال تنظیم"}
                </strong>
                <small>
                  {isConfirmed
                    ? "انتخاب واحد نهایی شده"
                    : planStatus
                      ? "پیش‌نویس ذخیره شده"
                      : "هنوز نهایی نشده است"}
                </small>
              </div>
            </div>
          </section>

          {planStatus && (
            <div
              className={`system-alert ${isConfirmed ? "alert-success" : "alert-info"}`}
            >
              <span className="alert-symbol">{isConfirmed ? "✓" : "i"}</span>
              <span>
                {isConfirmed
                  ? "این برنامه تأیید نهایی شده است و دیگر قابل ویرایش نیست."
                  : "یک پیش‌نویس برای این نیمسال ذخیره شده است."}
              </span>
            </div>
          )}

          <div className="toast-stack" aria-live="polite" aria-atomic="true">
            {error && (
              <div className="system-toast toast-error" role="alert">
                <span className="alert-symbol">!</span>
                <span>{error}</span>
                <button type="button" aria-label="بستن اعلان" onClick={() => setError("")}>×</button>
              </div>
            )}
            {notice && (
              <div className="system-toast toast-success" role="status">
                <span className="alert-symbol">✓</span>
                <span>{notice}</span>
                <button type="button" aria-label="بستن اعلان" onClick={() => setNotice("")}>×</button>
              </div>
            )}
          </div>

          <form onSubmit={generatePlans}>
            <section className="content-panel" id="courses">
              <div className="panel-heading">
                <div className="panel-heading-main">
                  <span className="section-number">۰۱</span>
                  <div>
                    <h2>انتخاب دروس</h2>
                    <p>درس‌هایی را که قصد داری این ترم برداری انتخاب کن.</p>
                  </div>
                </div>
                <span className="panel-counter">
                  {selectedCourses.length} از {courses.length} درس
                </span>
              </div>

              <div className="selection-progress">
                <div
                  className="selection-progress-fill"
                  style={{
                    width: `${courses.length ? (selectedCourses.length / courses.length) * 100 : 0}%`,
                  }}
                />
              </div>

              <div className="course-search-bar">
                <span aria-hidden="true">⌕</span>
                <input
                  type="search"
                  value={courseSearch}
                  onChange={(event) => setCourseSearch(event.target.value)}
                  placeholder="جست‌وجوی نام یا کد درس..."
                  aria-label="جست‌وجوی درس"
                />
                {courseSearch && (
                  <button type="button" onClick={() => setCourseSearch("")}>پاک کردن</button>
                )}
              </div>

              <div className="course-list" role="list">
                <div className="course-list-header">
                  <span>انتخاب</span>
                  <span>نام درس</span>
                  <span>واحد</span>
                  <span>کد درس</span>
                  <span>پیش‌نیاز و هم‌نیاز</span>
                  <span>جلسات ارائه</span>
                </div>
                {filteredCourses.map((course) => {
                  const checked = selectedCourses.includes(course.id);
                  const groups = groupsByCourse[course.id] || [];

                  return (
                    <label
                      key={course.id}
                      className={`course-list-row ${checked ? "is-selected" : ""}`}
                      role="listitem"
                    >
                      <span className="course-list-check">
                        <input
                          type="checkbox"
                          checked={checked}
                          disabled={isConfirmed}
                          onChange={() => toggleCourse(course.id)}
                        />
                      </span>
                      <strong className="course-list-name">{course.name}</strong>
                      <span className="course-list-credits">{course.credits}</span>
                      <span className="course-list-code">{course.code || "—"}</span>
                      <span className="course-list-requirements">
                        {(() => {
                          const relations = course.relations || [];
                          const prerequisites = relations.filter((relation) => relation.type === 0 || relation.type === "Prerequisite");
                          const corequisites = relations.filter((relation) => relation.type === 1 || relation.type === "Corequisite");
                          return relations.length ? (
                            <>
                              {prerequisites.length > 0 && <span><b>پیش‌نیاز:</b> {prerequisites.map((item) => item.code || item.name).join("، ")}</span>}
                              {corequisites.length > 0 && <span><b>هم‌نیاز:</b> {corequisites.map((item) => item.code || item.name).join("، ")}</span>}
                            </>
                          ) : <span>ندارد</span>;
                        })()}
                      </span>
                      <span className="course-list-meetings">
                        {groups.length === 0 ? "گروهی ثبت نشده" : groups.map((group) => {
                          const meetings = (group.meetings || []).map((meeting) => {
                            const day = days.find((item) => item.value === normalizeDay(meeting.dayOfWeek))?.label || "روز نامشخص";
                            return day + " " + formatTime(meeting.startTime) + " تا " + formatTime(meeting.endTime);
                          });
                          return (
                            <span className="course-list-meeting-group" key={group.id}>
                              <b>گروه {group.groupNumber}:</b> {meetings.length ? meetings.join("، ") : "زمان ثبت نشده"}
                            </span>
                          );
                        })}
                      </span>
                    </label>
                  );
                })}
              </div>

              {courses.length === 0 ? (
                <div className="empty-state">درسی برای این نیمسال ثبت نشده است.</div>
              ) : filteredCourses.length === 0 ? (
                <div className="empty-state">درسی با این نام یا کد پیدا نشد.</div>
              ) : null}
            </section>

            {selectedCourses.length > 0 && (
              <section className="content-panel" id="groups">
                <div className="panel-heading">
                  <div className="panel-heading-main">
                    <span className="section-number">۰۲</span>
                    <div>
                      <h2>اولویت‌بندی گروه‌های درسی</h2>
                      <p>
                        به گروه‌های موردعلاقه‌ات امتیاز بده تا در پیشنهادها
                        اولویت بیشتری داشته باشند.
                      </p>
                    </div>
                  </div>

                  <span className="panel-counter">
                    {preferredGroupList.length} گروه اولویت‌دار
                  </span>
                </div>

                <div className="info-strip">
                  <span>i</span>
                  امتیاز ۵ بالاترین اولویت است. اگر گروهی را امتیازدهی نکنی، همه
                  گروه‌های آن درس بررسی می‌شوند.
                </div>

                <div className="modern-group-list">
                  {courses
                    .filter((course) => selectedCourses.includes(course.id))
                    .map((course) => {
                      const groups = groupsByCourse[course.id] || [];

                      return (
                        <div className="modern-group-course" key={course.id}>
                          <div className="modern-group-course-header">
                            <div>
                              <span className="group-course-code">
                                {course.code}
                              </span>
                              <h3>{course.name}</h3>
                            </div>
                            <span className="group-count">
                              {groups.length} گروه
                            </span>
                          </div>

                          {groups.length === 0 ? (
                            <div className="empty-state compact">
                              برای این درس هنوز گروهی تعریف نشده است.
                            </div>
                          ) : (
                            <div className="modern-group-grid">
                              {groups.map((group) => {
                                const rating = preferredGroups[group.id] || 0;

                                const groupMeetings = (group.meetings || [])
                                  .slice()
                                  .sort((a, b) => {
                                    const difference =
                                      normalizeDay(a.dayOfWeek) -
                                      normalizeDay(b.dayOfWeek);

                                    return difference !== 0
                                      ? difference
                                      : String(a.startTime).localeCompare(
                                          String(b.startTime),
                                        );
                                  });

                                return (
                                  <div
                                    className={`modern-group-card ${rating ? "group-is-preferred" : ""}`}
                                    key={group.id}
                                  >
                                    <div className="modern-group-card-top">
                                      <div>
                                        <span className="group-label">
                                          گروه
                                        </span>
                                        <strong>{group.groupNumber}</strong>
                                      </div>

                                      <div className="group-rating">
                                        <span>
                                          {rating
                                            ? `${rating} از ۵`
                                            : "بدون اولویت"}
                                        </span>
                                        <div className="stars" dir="ltr">
                                          {[1, 2, 3, 4, 5].map((star) => (
                                            <button
                                              type="button"
                                              key={star}
                                              disabled={isConfirmed}
                                              className={
                                                star <= rating
                                                  ? "star active"
                                                  : "star"
                                              }
                                              aria-label={`اولویت ${star} از ۵`}
                                              onClick={() =>
                                                setGroupRating(group.id, star)
                                              }
                                            >
                                              ★
                                            </button>
                                          ))}
                                        </div>
                                      </div>
                                    </div>

                                    <div className="group-meta-row">
                                      <span>ظرفیت: {group.capacity} نفر</span>
                                      <span>
                                        {group.instructor?.fullName ||
                                          "مدرس تعیین نشده"}
                                      </span>
                                    </div>

                                    <div className="modern-meetings">
                                      {groupMeetings.length === 0 ? (
                                        <span>زمان کلاس ثبت نشده است.</span>
                                      ) : (
                                        groupMeetings.map((meeting) => {
                                          const dayLabel =
                                            dayNames[meeting.dayOfWeek] ||
                                            days.find(
                                              (day) =>
                                                day.value ===
                                                normalizeDay(meeting.dayOfWeek),
                                            )?.label ||
                                            "روز نامشخص";

                                          return (
                                            <div
                                              key={meeting.id}
                                              className="modern-meeting"
                                            >
                                              <span>{dayLabel}</span>
                                              <strong>
                                                {formatTime(meeting.startTime)}
                                                {" تا "}
                                                {formatTime(meeting.endTime)}
                                              </strong>
                                            </div>
                                          );
                                        })
                                      )}
                                    </div>
                                  </div>
                                );
                              })}
                            </div>
                          )}
                        </div>
                      );
                    })}
                </div>
              </section>
            )}

            <section className="content-panel" id="passed-courses">
              <div className="panel-heading">
                <div className="panel-heading-main">
                  <span className="section-number">۰۳</span>
                  <div>
                    <h2>پیش‌نیازها و هم‌نیازها</h2>
                    <p>با انتخاب هر درس، فقط روابط آموزشی همان درس نمایش داده می‌شوند. درس‌هایی را که قبلاً گذرانده‌ای علامت بزن.</p>
                  </div>
                </div>
                <span className="panel-counter">{passedCourses.length} درس مرتبطِ گذرانده‌شده</span>
              </div>

              {selectedCourses.length === 0 ? (
                <div className="empty-state">برای مشاهده پیش‌نیازها و هم‌نیازها، ابتدا یک درس از فهرست بالا انتخاب کن.</div>
              ) : (
                <div className="requirements-list">
                  {courses.filter((course) => selectedCourses.includes(course.id)).map((course) => {
                    const relations = courseRequirements[course.id] || [];
                    const requirementsLoaded = Object.prototype.hasOwnProperty.call(courseRequirements, course.id);
                    const prerequisites = relations.filter((relation) => relation.type === 0 || relation.type === "Prerequisite");
                    const corequisites = relations.filter((relation) => relation.type === 1 || relation.type === "Corequisite");

                    return (
                      <div className="requirements-course" key={course.id}>
                        <div className="requirements-course-title">
                          <strong>{course.name}</strong>
                          <span>{course.code}</span>
                        </div>
                        {!requirementsLoaded ? (
                          <p className="requirements-empty">در حال دریافت روابط آموزشی...</p>
                        ) : relations.length === 0 ? (
                          <p className="requirements-empty">برای این درس پیش‌نیاز یا هم‌نیازی ثبت نشده است.</p>
                        ) : (
                          <div className="requirements-groups">
                            {[
                              { title: "پیش‌نیازها", items: prerequisites, kind: "prerequisite" },
                              { title: "هم‌نیازها", items: corequisites, kind: "corequisite" },
                            ].filter((group) => group.items.length > 0).map((group) => (
                              <div className="requirements-group" key={group.kind}>
                                <h4>{group.title}</h4>
                                {group.items.map((relation) => {
                                  const alreadySelected = selectedCourses.includes(relation.id);
                                  const passed = passedCourses.includes(relation.id);
                                  return (
                                    <label className="requirement-row" key={relation.id}>
                                      <input
                                        type="checkbox"
                                        checked={passed}
                                        disabled={isConfirmed}
                                        onChange={() => togglePassedCourse(relation.id)}
                                      />
                                      <span className="requirement-course-info">
                                        <strong>{relation.name}</strong>
                                        <small>{relation.code} · {relation.credits} واحد</small>
                                      </span>
                                      {alreadySelected && <span className="requirement-status">در انتخاب این ترم</span>}
                                      <span className="requirement-check-label">{passed ? "قبلاً گذرانده‌ام" : "قبلاً نگذرانده‌ام"}</span>
                                    </label>
                                  );
                                })}
                              </div>
                            ))}
                          </div>
                        )}
                      </div>
                    );
                  })}
                </div>
              )}
            </section>

            <section className="content-panel">
              <div className="panel-heading">
                <div className="panel-heading-main">
                  <span className="section-number">۰۴</span>
                  <div>
                    <h2>محدوده واحدهای انتخابی</h2>
                    <p>محدوده تعداد واحدهایی را که می‌خواهی برداری تعیین کن.</p>
                  </div>
                </div>
              </div>

              <div className="credit-settings">
                <label className="modern-field">
                  <span>حداقل تعداد واحد</span>
                  <div className="field-control">
                    <input
                      type="number"
                      min="1"
                      max="30"
                      disabled={isConfirmed}
                      value={minCredits}
                      onChange={(event) => {
                        setMinCredits(event.target.value);
                        setValidationResult(null);
                      }}
                    />
                    <small>واحد</small>
                  </div>
                </label>

                <div className="credit-range-divider">
                  <span>تا</span>
                </div>

                <label className="modern-field">
                  <span>حداکثر تعداد واحد</span>
                  <div className="field-control">
                    <input
                      type="number"
                      min="1"
                      max="30"
                      disabled={isConfirmed}
                      value={maxCredits}
                      onChange={(event) => {
                        setMaxCredits(event.target.value);
                        setValidationResult(null);
                      }}
                    />
                    <small>واحد</small>
                  </div>
                </label>
              </div>
            </section>

            <section className="content-panel" id="preferences">
              <div className="panel-heading">
                <div className="panel-heading-main">
                  <span className="section-number">۰۵</span>
                  <div>
                    <h2>ترجیحات زمانی</h2>
                    <p>
                      روزها و ساعت‌هایی را که برای حضور در دانشگاه مناسب‌تر
                      هستند مشخص کن.
                    </p>
                  </div>
                </div>
              </div>

              <div className="preference-block">
                <div className="preference-title">
                  <strong>روزهای ترجیحی</strong>
                  <span>روزهایی که ترجیح می‌دهی کلاس داشته باشی</span>
                </div>

                <div className="modern-choice-grid">
                  {days.map((day) => (
                    <button
                      type="button"
                      key={day.value}
                      disabled={isConfirmed}
                      className={`modern-choice ${preferredDays.includes(day.value) ? "choice-active" : ""}`}
                      onClick={() => toggleDay(day.value)}
                    >
                      <span className="choice-indicator">
                        {preferredDays.includes(day.value) ? "✓" : ""}
                      </span>
                      {day.label}
                    </button>
                  ))}
                </div>
              </div>

              <div className="preference-divider" />

              <div className="preference-block">
                <div className="preference-title">
                  <strong>ساعت‌های ترجیحی</strong>
                  <span>بازه‌های زمانی مناسب برای تشکیل کلاس</span>
                </div>

                <div className="modern-choice-grid time-choice-grid">
                  {timeSlots.map((slot) => {
                    const active = preferredTimes.some(
                      (item) => item.startTime === slot.startTime,
                    );

                    return (
                      <button
                        type="button"
                        key={slot.startTime}
                        disabled={isConfirmed}
                        className={`modern-choice ${active ? "choice-active" : ""}`}
                        onClick={() => toggleTime(slot)}
                      >
                        <span className="choice-indicator">
                          {active ? "✓" : ""}
                        </span>
                        {slot.label}
                      </button>
                    );
                  })}
                </div>
              </div>
            </section>

            <div className="generate-area">
              <div>
                <span className="generate-area-icon">✦</span>
                <div>
                  <strong>آماده‌ای برنامه‌ات را بسازی؟</strong>
                  <p>
                    ترکیب‌های ممکن بر اساس انتخاب‌ها و ترجیحاتت بررسی می‌شوند.
                  </p>
                </div>
              </div>

              <button
                className="generate-button"
                type="submit"
                disabled={generating || courses.length === 0 || isConfirmed}
              >
                {generating
                  ? "در حال بررسی ترکیب‌ها..."
                  : "تولید برنامه پیشنهادی"}
                <span>←</span>
              </button>
            </div>
          </form>

          {plans.length > 0 && (
            <section className="results-section" id="results">
              <div className="results-heading">
                <div>
                  <span className="page-eyebrow">نتایج هوشمند</span>
                  <h2>برنامه‌های پیشنهادی تو</h2>
                  <p>
                    از بین ترکیب‌های معتبر، برنامه مناسب‌تر را انتخاب و در صورت
                    نیاز ویرایش کن.
                  </p>
                </div>
                <span className="results-count">{plans.length} پیشنهاد</span>
              </div>

              <div className="plan-tabs">
                {plans.map((plan, index) => (
                  <button
                    key={index}
                    className={selectedPlan === index ? "active" : ""}
                    onClick={() => choosePlan(index)}
                    disabled={isConfirmed}
                    type="button"
                  >
                    <span className="plan-tab-number">۰{index + 1}</span>
                    <span className="plan-tab-text">
                      <strong>برنامه {index + 1}</strong>
                      <small>{plan.totalCredits} واحد</small>
                    </span>
                    {selectedPlan === index && (
                      <span className="plan-tab-check">✓</span>
                    )}
                  </button>
                ))}
              </div>

              {activePlan && (
                <>
                  <div className="plan-metrics">
                    <div className="plan-metric">
                      <span className="metric-icon">▤</span>
                      <div>
                        <small>مجموع واحدها</small>
                        <strong>{selectedPlanCredits}</strong>
                      </div>
                    </div>

                    <div className="plan-metric">
                      <span className="metric-icon">✦</span>
                      <div>
                        <small>امتیاز برنامه</small>
                        <strong>{activePlan.score}</strong>
                      </div>
                    </div>

                    <div className="plan-metric">
                      <span className="metric-icon">◫</span>
                      <div>
                        <small>تعداد دروس</small>
                        <strong>{selectedPlanCourses.length}</strong>
                      </div>
                    </div>

                    <div className="plan-metric">
                      <span className="metric-icon">◷</span>
                      <div>
                        <small>تعداد جلسات</small>
                        <strong>{weeklyMeetings.length}</strong>
                      </div>
                    </div>
                  </div>

                  <section className="content-panel">
                    <div className="panel-heading">
                      <div className="panel-heading-main">
                        <span className="section-number">۰۶</span>
                        <div>
                          <h2>دروس و ویرایش گروه‌ها</h2>
                          <p>
                            می‌توانی گروه هر درس را تغییر بدهی. برنامه هفتگی با
                            انتخاب گروه جدید به‌روزرسانی می‌شود.
                          </p>
                        </div>
                      </div>
                    </div>

                    <div className="editable-course-list">
                      {selectedPlanCourses.map((course) => {
                        const groups = groupsByCourse[course.courseId] || [];

                        return (
                          <div
                            key={course.courseId}
                            className="editable-course-row"
                          >
                            <div className="editable-course-info">
                              <span className="editable-course-code">
                                {course.code}
                              </span>
                              <strong>{course.name}</strong>
                              <small>{course.credits} واحد</small>
                            </div>

                            <label className="modern-select-label">
                              <span>گروه انتخابی</span>
                              <select
                                value={course.selectedGroupId || ""}
                                disabled={isConfirmed}
                                onChange={(event) =>
                                  changePlanGroup(
                                    course.courseId,
                                    event.target.value,
                                  )
                                }
                              >
                                {groups.map((group) => (
                                  <option key={group.id} value={group.id}>
                                    گروه {group.groupNumber}
                                  </option>
                                ))}
                              </select>
                            </label>

                            <div className="editable-teacher">
                              <span>مدرس</span>
                              <strong>
                                {course.selectedGroup?.instructor?.fullName ||
                                  course.instructorName ||
                                  "مدرس تعیین نشده"}
                              </strong>
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  </section>

                  <section className="content-panel" id="timetable">
                    <div className="panel-heading">
                      <div className="panel-heading-main">
                        <span className="section-number">۰۷</span>
                        <div>
                          <h2>برنامه هفتگی</h2>
                          <p>زمان‌بندی کلاس‌ها بر اساس گروه‌های انتخاب‌شده.</p>
                        </div>
                      </div>
                      <span className="panel-counter">
                        {weeklyMeetings.length} جلسه در هفته
                      </span>
                    </div>

                    <div className="modern-weekly-grid">
                      {days.map((day, dayIndex) => {
                        const meetings = weeklyMeetings
                          .filter((meeting) => meeting.dayOfWeek === day.value)
                          .sort((a, b) =>
                            String(a.startTime).localeCompare(
                              String(b.startTime),
                            ),
                          );

                        return (
                          <div className="modern-day-column" key={day.value}>
                            <div className="modern-day-heading">
                              <span className="day-index">۰{dayIndex + 1}</span>
                              <strong>{day.label}</strong>
                              <small>{meetings.length} کلاس</small>
                            </div>

                            <div className="modern-day-content">
                              {meetings.length === 0 ? (
                                <div className="modern-no-class">
                                  <span>–</span>
                                  <small>بدون کلاس</small>
                                </div>
                              ) : (
                                meetings.map((meeting, index) => (
                                  <div
                                    className={`modern-meeting-card meeting-color-${Math.max(0, selectedPlanCourses.findIndex((course) => course.courseId === meeting.courseId)) % 6}`}
                                    key={`${meeting.meetingId || meeting.groupId}-${index}`}
                                  >
                                    <strong>{meeting.courseName}</strong>
                                    <span>
                                      {formatTime(meeting.startTime)}
                                      {" تا "}
                                      {formatTime(meeting.endTime)}
                                    </span>
                                  </div>
                                ))
                              )}
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  </section>

                  <section className="content-panel validation-section">
                    <div className="validation-content">
                      <div className="validation-icon">✓</div>
                      <div>
                        <h3>اعتبارسنجی برنامه</h3>
                        <p>
                          برنامه را از نظر تداخل زمانی، پیش‌نیاز، هم‌نیاز و
                          محدوده واحدها بررسی کن.
                        </p>
                      </div>
                    </div>

                    <button
                      type="button"
                      className="secondary-button"
                      onClick={validatePlan}
                      disabled={validating || isConfirmed}
                    >
                      {validating
                        ? "در حال اعتبارسنجی..."
                        : "بررسی اعتبار برنامه"}
                    </button>

                    {validationResult && (
                      <div
                        className={`validation-result ${validationResult.valid ? "valid" : "invalid"}`}
                      >
                        <strong>
                          {validationResult.valid
                            ? "برنامه معتبر است"
                            : "برنامه نیاز به اصلاح دارد"}
                        </strong>

                        <p>{validationResult.message}</p>

                        {validationResult.totalCredits !== undefined &&
                          validationResult.totalCredits !== null && (
                            <span>
                              مجموع واحدهای بررسی‌شده:{" "}
                              {validationResult.totalCredits}
                            </span>
                          )}
                      </div>
                    )}
                  </section>

                  <section className="content-panel final-panel">
                    <div className="panel-heading">
                      <div className="panel-heading-main">
                        <span className="section-number">۰۸</span>
                        <div>
                          <h2>ذخیره و تأیید نهایی</h2>
                          <p>پس از بررسی برنامه، آن را ذخیره یا نهایی کن.</p>
                        </div>
                      </div>

                      <span
                        className={`final-status ${isConfirmed ? "final-status-done" : ""}`}
                      >
                        {isConfirmed ? "تأیید نهایی شده" : "پیش‌نویس"}
                      </span>
                    </div>

                    {lastSaved && (
                      <p className="last-saved">
                        آخرین ذخیره:{" "}
                        {new Date(lastSaved).toLocaleString("fa-IR")}
                      </p>
                    )}

                    <div className="final-action-buttons">
                      <button
                        type="button"
                        className="secondary-button"
                        onClick={saveDraft}
                        disabled={saving || confirming || isConfirmed}
                      >
                        {saving ? "در حال ذخیره..." : "ذخیره پیش‌نویس"}
                      </button>

                      <button
                        type="button"
                        className="generate-button"
                        onClick={confirmPlan}
                        disabled={
                          saving || confirming || validating || isConfirmed
                        }
                      >
                        {confirming ? "در حال تأیید..." : "تأیید نهایی برنامه"}
                        <span>✓</span>
                      </button>
                    </div>

                    {isConfirmed && (
                      <div className="validation-result valid">
                        <strong>برنامه با موفقیت تأیید شده است.</strong>
                        <p>
                          برنامه انتخاب واحد شما در سامانه ذخیره شده و وضعیت آن
                          نهایی است.
                        </p>
                      </div>
                    )}
                  </section>
                  {isConfirmed && (
  <section className="content-panel export-panel">
    <div className="panel-heading">
      <div className="panel-heading-main">
        <span className="section-number">۰۹</span>
        <div>
          <h2>دریافت برنامه هفتگی</h2>
          <p>
            انتخاب واحد شما نهایی شده است. می‌توانی نسخه تصویری
            یا PDF برنامه هفتگی خود را دریافت کنی.
          </p>
        </div>
      </div>

      <span className="final-status final-status-done">
        آماده دریافت
      </span>
    </div>

    <div className="export-preview">
      <div className="export-preview-icon">▦</div>

      <div className="export-preview-text">
        <strong>برنامه هفتگی تأییدشده</strong>
        <span>
          {term?.title || "نیمسال تحصیلی"} ·
          {" "}{selectedPlanCredits} واحد درسی ·
          {" "}{weeklyMeetings.length} جلسه
        </span>
      </div>
    </div>

    <div className="export-actions">
      <button
        type="button"
        className="export-button export-pdf"
        disabled={exporting}
        onClick={() => exportSchedule("pdf")}
      >
        <span className="export-button-icon">PDF</span>
        <span>
          <strong>
            {exporting ? "در حال آماده‌سازی..." : "دریافت فایل PDF"}
          </strong>
          <small>مناسب چاپ و نگهداری</small>
        </span>
      </button>

      <button
        type="button"
        className="export-button export-image"
        disabled={exporting}
        onClick={() => exportSchedule("png")}
      >
        <span className="export-button-icon">PNG</span>
        <span>
          <strong>
            {exporting ? "در حال آماده‌سازی..." : "دریافت تصویر برنامه"}
          </strong>
          <small>تصویر باکیفیت برای گوشی</small>
        </span>
      </button>
    </div>

    <div className="schedule-export-wrapper">
      <div className="schedule-export-card" ref={exportRef}>
        <div className="schedule-export-header">
          <div className="schedule-export-brand">
            <span>SP</span>
            <div>
              <strong>Smart Planner</strong>
              <small>برنامه هفتگی دانشجو</small>
            </div>
          </div>

          <div className="schedule-export-term">
            <strong>{term?.title || "برنامه هفتگی"}</strong>
            <span>
              کد نیمسال: {term?.code || "—"}
            </span>
          </div>
        </div>

        <div className="schedule-export-summary">
          <div>
            <span>تعداد دروس</span>
            <strong>{selectedPlanCourses.length}</strong>
          </div>

          <div>
            <span>مجموع واحدها</span>
            <strong>{selectedPlanCredits}</strong>
          </div>

          <div>
            <span>تعداد جلسات</span>
            <strong>{weeklyMeetings.length}</strong>
          </div>

          <div>
            <span>وضعیت</span>
            <strong>تأیید نهایی</strong>
          </div>
        </div>

        <div className="schedule-export-grid">
          {days.map((day) => {
            const meetings = weeklyMeetings
              .filter(
                (meeting) => meeting.dayOfWeek === day.value,
              )
              .sort((a, b) =>
                String(a.startTime).localeCompare(
                  String(b.startTime),
                ),
              );

            return (
              <div className="schedule-export-day" key={day.value}>
                <div className="schedule-export-day-title">
                  {day.label}
                </div>

                <div className="schedule-export-day-content">
                  {meetings.length === 0 ? (
                    <div className="schedule-export-empty">
                      بدون کلاس
                    </div>
                  ) : (
                    meetings.map((meeting, index) => (
                      <div
                        className={`schedule-export-meeting export-color-${Math.max(0, selectedPlanCourses.findIndex((course) => course.courseId === meeting.courseId)) % 6}`}
                        key={`${meeting.meetingId || meeting.groupId}-${index}`}
                      >
                        <strong>
                          {meeting.courseName || "درس"}
                        </strong>

                        <span>
                          {formatTime(meeting.startTime)}
                          {" تا "}
                          {formatTime(meeting.endTime)}
                        </span>
                      </div>
                    ))
                  )}
                </div>
              </div>
            );
          })}
        </div>

        <div className="schedule-export-footer">
          <span>
            این برنامه از سامانه Smart Planner تولید شده است.
          </span>
          <strong>وضعیت: تأیید نهایی</strong>
        </div>
      </div>
    </div>
  </section>
)}
                </>
              )}
            </section>
          )}

          <footer className="dashboard-footer">
            <div className="footer-brand">
              <span>SP</span>
              <strong>Smart Planner</strong>
            </div>
            <p>دستیار هوشمند برنامه‌ریزی تحصیلی</p>
            <span>© 2026 Smart Planner</span>
          </footer>
        </main>
      </div>
    </div>
  );
}

export default App;
