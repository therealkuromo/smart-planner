import { useCallback, useEffect, useMemo, useState } from "react";
import "./AdminPanel.css";

const API = import.meta.env.VITE_API_URL || "http://localhost:5013";
const UNIVERSITY_ID = "bd158b9c-7ad1-4ee8-972b-8881a7dc42c1";
const PROGRAM_ID = "0987b44e-1fd8-4c02-8552-bd1897fc5e95";

const TABS = [
  ["terms", "نیمسال‌های تحصیلی"],
  ["catalog", "بانک مرکزی دروس"],
  ["program", "دروس رشته"],
  ["offerings", "ارائه‌های ترمی"],
  ["groups", "گروه‌ها و جلسات"],
  ["instructors", "استادان"],
  ["relations", "پیش‌نیاز و هم‌نیاز"],
];
const DAYS = ["شنبه", "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه"];
const DAY_VALUES = ["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];
const TYPES = ["نظری", "عملی", "نظری-عملی"];
const compareFa = (a, b) => String(a || "").localeCompare(String(b || ""), "fa", { numeric: true, sensitivity: "base" });
const sortByText = (items, selector) => [...items].sort((a, b) => compareFa(selector(a), selector(b)));
const sortByGroupNumber = items => [...items].sort((a, b) => Number(a.groupNumber ?? a.number ?? 0) - Number(b.groupNumber ?? b.number ?? 0));
const sortMeetings = items => [...items].sort((a, b) => {
  const dayIndex = value => {
    const named = DAY_VALUES.indexOf(value);
    return named >= 0 ? named : Number(value);
  };
  return dayIndex(a.dayOfWeek) - dayIndex(b.dayOfWeek) || String(a.startTime || "").localeCompare(String(b.startTime || ""));
});

const EMPTY = {
  term: { code: "", title: "", startDate: "", endDate: "" },
  catalog: { title: "", englishTitle: "", description: "", globalCode: "" },
  program: { catalogCourseId: "", localCode: "", credits: 3, type: 0, isMandatory: true, recommendedSemester: "" },
  instructor: { firstName: "", lastName: "", personnelCode: "", phoneNumber: "" },
  offering: { programCourseId: "" },
  group: { groupNumber: 1, capacity: 30, instructorId: "" },
  meeting: { dayOfWeek: 0, startTime: "08:00", endTime: "10:00" },
  relation: { relatedProgramCourseId: "", type: 0 },
};

async function api(path, options = {}) {
  const response = await fetch(API + path, {
    ...options,
    headers: {
      ...(options.body ? { "Content-Type": "application/json" } : {}),
      ...(sessionStorage.getItem("sp_admin_token")
        ? { Authorization: "Bearer " + sessionStorage.getItem("sp_admin_token") }
        : {}),
      ...options.headers,
    },
  });
  if (response.status === 401) {
    sessionStorage.removeItem("sp_admin_token");
    window.location.replace("/admin/login");
    throw new Error("نشست مدیر منقضی شده است. دوباره وارد شوید.");
  }
  const raw = await response.text();
  let data = null;
  if (raw) {
    try { data = JSON.parse(raw); } catch { data = raw; }
  }
  if (!response.ok) {
    let message = typeof data === "string" ? data : data?.message || data?.Message || data?.detail;
    if (!message && data?.errors && typeof data.errors === "object") {
      message = Object.entries(data.errors)
        .flatMap(([field, messages]) => (Array.isArray(messages) ? messages : [messages]).map(item => field + ": " + item))
        .join(" | ");
    }
    message = message || data?.title || "خطای سرور (" + response.status + ")";
    throw new Error(message);
  }
  return data;
}

function Field({ label, children }) {
  return <label className="admin-field"><span>{label}</span>{children}</label>;
}
function Input({ label, ...props }) {
  return <Field label={label}><input className="admin-input" {...props} /></Field>;
}
function Select({ label, children, ...props }) {
  return <Field label={label}><select className="admin-input" {...props}>{children}</select></Field>;
}
function Button({ children, variant = "primary", ...props }) {
  return <button type="button" className={"admin-btn " + variant} {...props}>{children}</button>;
}
function Empty({ children = "موردی برای نمایش وجود ندارد." }) {
  return <div className="admin-empty">{children}</div>;
}
function Item({ title, detail, actions }) {
  return <div className="admin-item"><div className="admin-item-info"><strong>{title}</strong><span>{detail}</span></div><div className="admin-item-actions">{actions}</div></div>;
}
function FormActions({ editing, onCancel, busy }) {
  return <div className="admin-form-actions"><button className="admin-btn primary" disabled={busy}>{editing ? "ذخیره تغییرات" : "ثبت اطلاعات"}</button>{editing && <Button variant="secondary" onClick={onCancel}>انصراف</Button>}</div>;
}

export default function AdminPanel() {
  const [tab, setTab] = useState("terms");
  const [terms, setTerms] = useState([]);
  const [catalog, setCatalog] = useState([]);
  const [programCourses, setProgramCourses] = useState([]);
  const [offerings, setOfferings] = useState([]);
  const [instructors, setInstructors] = useState([]);
  const [groups, setGroups] = useState([]);
  const [meetings, setMeetings] = useState([]);
  const [relations, setRelations] = useState([]);
  const [activeTermId, setActiveTermId] = useState("");
  const [selectedOfferingId, setSelectedOfferingId] = useState("");
  const [selectedGroupId, setSelectedGroupId] = useState("");
  const [selectedProgramCourseId, setSelectedProgramCourseId] = useState("");
  const [search, setSearch] = useState("");
  const [forms, setForms] = useState(EMPTY);
  const [editing, setEditing] = useState(null);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const activeTerm = terms.find(x => x.id === activeTermId);
  const selectedOffering = offerings.find(x => x.id === selectedOfferingId);
  const selectedProgramCourse = programCourses.find(x => x.id === selectedProgramCourseId);
  const selectedGroup = groups.find(x => x.id === selectedGroupId);

  const setForm = (key, value) => setForms(current => ({ ...current, [key]: { ...current[key], ...value } }));
  const resetForm = key => {
    setForms(current => ({ ...current, [key]: { ...EMPTY[key] } }));
    setEditing(null);
  };
  const fail = err => { setError(err?.message || "عملیات ناموفق بود."); setSuccess(""); };
  const succeed = message => { setSuccess(message); setError(""); };
  const run = async (action, message) => {
    setBusy(true); setError(""); setSuccess("");
    try { await action(); if (message) succeed(message); }
    catch (err) { fail(err); }
    finally { setBusy(false); }
  };

  const loadTerms = useCallback(async () => {
    const data = await api("/api/academic-terms");
    const list = sortByText(Array.isArray(data) ? data : [], x => x.title || x.code);
    setTerms(list);
    setActiveTermId(current => current && list.some(x => x.id === current) ? current : (list.find(x => x.status === 1 || x.status === "Active")?.id || list[0]?.id || ""));
  }, []);
  const loadCatalog = useCallback(async () => {
    const data = await api("/api/catalog/courses");
    setCatalog(sortByText(Array.isArray(data) ? data : [], x => x.title));
  }, []);
  const loadProgramCourses = useCallback(async () => {
    const data = await api("/api/program-courses?academicProgramId=" + PROGRAM_ID);
    setProgramCourses(sortByText(Array.isArray(data) ? data : [], x => x.catalogTitle || x.localCode));
  }, []);
  const loadOfferings = useCallback(async () => {
    if (!activeTermId) return [];
    const data = await api("/api/term-course-offerings?academicTermId=" + activeTermId + "&academicProgramId=" + PROGRAM_ID);
    return sortByText(Array.isArray(data) ? data : [], x => x.courseTitle || x.catalogTitle || x.localCode);
  }, [activeTermId]);
  const loadInstructors = useCallback(async () => {
    const data = await api("/api/instructors?universityId=" + UNIVERSITY_ID);
    setInstructors(sortByText(Array.isArray(data) ? data : [], x => x.fullName || [x.firstName, x.lastName].filter(Boolean).join(" ")));
  }, []);
  const loadGroups = useCallback(async () => {
    if (!selectedOfferingId) return [];
    const data = await api("/api/term-course-offerings/" + selectedOfferingId + "/groups");
    return sortByGroupNumber(Array.isArray(data) ? data : []);
  }, [selectedOfferingId]);
  const loadMeetings = useCallback(async () => {
    if (!selectedOfferingId || !selectedGroupId) return [];
    const data = await api("/api/term-course-offerings/" + selectedOfferingId + "/groups/" + selectedGroupId + "/meetings");
    return sortMeetings(Array.isArray(data) ? data : []);
  }, [selectedOfferingId, selectedGroupId]);
  const loadRelations = useCallback(async () => {
    if (!selectedProgramCourseId) return [];
    const data = await api("/api/program-courses/" + selectedProgramCourseId);
    return sortByText(data?.relations || [], x => x.relatedCourse?.title || x.relatedCourse?.localCode);
  }, [selectedProgramCourseId]);

  const refreshAll = useCallback(async () => {
    await Promise.all([loadTerms(), loadCatalog(), loadProgramCourses(), loadInstructors()]);
  }, [loadTerms, loadCatalog, loadProgramCourses, loadInstructors]);

  useEffect(() => {
    let alive = true;
    (async () => {
      setLoading(true);
      try { await refreshAll(); }
      catch (err) { if (alive) fail(err); }
      finally { if (alive) setLoading(false); }
    })();
    return () => { alive = false; };
  }, [refreshAll]);
  useEffect(() => { loadOfferings().then(setOfferings).catch(fail); }, [loadOfferings]);
  useEffect(() => { loadGroups().then(setGroups).catch(fail); }, [loadGroups]);
  useEffect(() => { loadMeetings().then(setMeetings).catch(fail); }, [loadMeetings]);
  useEffect(() => { loadRelations().then(setRelations).catch(fail); }, [loadRelations]);

  const filteredCatalog = useMemo(() => {
    const q = search.trim().toLocaleLowerCase();
    if (!q) return catalog;
    return catalog.filter(x => (x.title || "").toLocaleLowerCase().includes(q) || (x.englishTitle || "").toLocaleLowerCase().includes(q) || (x.codes || []).some(c => (c.code || "").toLocaleLowerCase().includes(q)));
  }, [catalog, search]);
  const filteredProgramCourses = useMemo(() => {
    const q = search.trim().toLocaleLowerCase();
    if (!q) return programCourses;
    return programCourses.filter(x => (x.localCode || "").toLocaleLowerCase().includes(q) || (x.catalogTitle || "").toLocaleLowerCase().includes(q));
  }, [programCourses, search]);

  const saveTerm = async e => {
    e.preventDefault();
    await run(async () => {
      const body = { ...forms.term };
      if (editing?.kind === "term") await api("/api/academic-terms/" + editing.id, { method: "PUT", body: JSON.stringify(body) });
      else {
        const created = await api("/api/academic-terms", { method: "POST", body: JSON.stringify(body) });
        if (created?.id) await api("/api/academic-terms/" + created.id + "/university/" + UNIVERSITY_ID, { method: "PUT" });
      }
      resetForm("term"); await loadTerms();
    }, "نیمسال ذخیره شد.");
  };
  const editTerm = term => {
    setEditing({ kind: "term", id: term.id });
    setForms(x => ({ ...x, term: { code: term.code || "", title: term.title || "", startDate: String(term.startDate || "").slice(0, 10), endDate: String(term.endDate || "").slice(0, 10) } }));
  };
  const activateTerm = id => run(async () => {
    const term = terms.find(x => x.id === id);
    if (term && !term.universityId) await api("/api/academic-terms/" + id + "/university/" + UNIVERSITY_ID, { method: "PUT" });
    await api("/api/academic-terms/" + id + "/activate", { method: "POST" });
    await loadTerms();
  }, "نیمسال فعال به‌روزرسانی شد.");
  const deleteTerm = id => {
    const item = terms.find(x => x.id === id);
    if (!item || !window.confirm("نیمسال «" + item.title + "» و تمام ارائه‌ها، گروه‌ها، جلسات و برنامه‌های انتخاب واحد وابسته حذف شوند؟ این عملیات برگشت‌پذیر نیست.")) return;
    run(async () => {
      await api("/api/academic-terms/" + id, { method: "DELETE" });
      if (editing?.kind === "term" && editing.id === id) resetForm("term");
      await loadTerms();
    }, "نیمسال حذف شد.");
  };

  const saveCatalog = async e => {
    e.preventDefault();
    await run(async () => {
      const body = forms.catalog;
      if (editing?.kind === "catalog") await api("/api/catalog/courses/" + editing.id, { method: "PUT", body: JSON.stringify({ title: body.title, englishTitle: body.englishTitle || null, description: body.description || null }) });
      else await api("/api/catalog/courses", { method: "POST", body: JSON.stringify(body) });
      resetForm("catalog"); await loadCatalog();
    }, "درس بانک مرکزی ذخیره شد.");
  };
  const editCatalog = item => {
    setEditing({ kind: "catalog", id: item.id });
    setForms(x => ({ ...x, catalog: { title: item.title || "", englishTitle: item.englishTitle || "", description: item.description || "", globalCode: "" } }));
  };
  const deleteCatalog = item => {
    if (!window.confirm("درس «" + item.title + "» از بانک مرکزی و تمام وابستگی‌های آن شامل دروس رشته، روابط، ارائه‌ها، گروه‌ها، جلسات و انتخاب‌واحدهای مرتبط حذف شوند؟ این عملیات برگشت‌پذیر نیست.")) return;
    run(async () => {
      await api("/api/catalog/courses/" + item.id, { method: "DELETE" });
      if (editing?.kind === "catalog" && editing.id === item.id) resetForm("catalog");
      await loadCatalog();
    }, "درس از بانک مرکزی حذف شد.");
  };

  const saveProgramCourse = async e => {
    e.preventDefault();
    await run(async () => {
      const f = forms.program;
      const body = { localCode: f.localCode, credits: Number(f.credits), type: Number(f.type), isMandatory: Boolean(f.isMandatory), recommendedSemester: f.recommendedSemester === "" ? null : Number(f.recommendedSemester), isActive: true };
      if (editing?.kind === "program") await api("/api/program-courses/" + editing.id, { method: "PUT", body: JSON.stringify(body) });
      else await api("/api/program-courses", { method: "POST", body: JSON.stringify({ ...body, academicProgramId: PROGRAM_ID, catalogCourseId: f.catalogCourseId }) });
      resetForm("program"); await loadProgramCourses();
    }, "درس به برنامه رشته اضافه شد.");
  };
  const editProgramCourse = item => {
    setEditing({ kind: "program", id: item.id });
    setForms(x => ({ ...x, program: { catalogCourseId: item.catalogCourseId, localCode: item.localCode, credits: item.credits, type: item.type, isMandatory: item.isMandatory, recommendedSemester: item.recommendedSemester ?? "" } }));
  };
  const toggleProgramCourse = item => run(async () => {
    await api("/api/program-courses/" + item.id, { method: "PUT", body: JSON.stringify({ localCode: item.localCode, credits: item.credits, type: item.type, isMandatory: item.isMandatory, recommendedSemester: item.recommendedSemester, isActive: !item.isActive }) });
    await loadProgramCourses();
  }, item.isActive ? "درس رشته غیرفعال شد." : "درس رشته فعال شد.");
  const deleteProgramCourse = item => {
    if (!window.confirm("درس «" + item.localCode + " - " + item.catalogTitle + "» و تمام روابط، ارائه‌ها، گروه‌ها، جلسات و انتخاب‌واحدهای مرتبط حذف شوند؟ این عملیات برگشت‌پذیر نیست.")) return;
    run(async () => {
      await api("/api/program-courses/" + item.id, { method: "DELETE" });
      if (selectedProgramCourseId === item.id) {
        setSelectedProgramCourseId("");
        setRelations([]);
      }
      if (editing?.kind === "program" && editing.id === item.id) resetForm("program");
      await loadProgramCourses();
    }, "درس از برنامه رشته حذف شد.");
  };

  const saveOffering = async e => {
    e.preventDefault();
    if (!activeTermId) { fail(new Error("ابتدا یک نیمسال انتخاب کنید.")); return; }
    await run(async () => {
      await api("/api/term-course-offerings", { method: "POST", body: JSON.stringify({ academicTermId: activeTermId, programCourseId: forms.offering.programCourseId }) });
      setForm("offering", { programCourseId: "" }); setOfferings(await loadOfferings());
    }, "ارائه درس برای نیمسال ثبت شد.");
  };
  const toggleOffering = item => run(async () => {
    await api("/api/term-course-offerings/" + item.id + "/status?isActive=" + (!item.isActive), { method: "PATCH" });
    setOfferings(await loadOfferings());
  }, item.isActive ? "ارائه غیرفعال شد." : "ارائه فعال شد.");
  const deleteOffering = item => {
    if (!window.confirm("ارائه «" + item.localCode + " - " + item.courseTitle + "» و تمام گروه‌ها، جلسات و انتخاب‌واحدهای وابسته حذف شوند؟ این عملیات برگشت‌پذیر نیست.")) return;
    run(async () => {
      await api("/api/term-course-offerings/" + item.id, { method: "DELETE" });
      if (selectedOfferingId === item.id) {
        setSelectedOfferingId("");
        setSelectedGroupId("");
        setGroups([]);
        setMeetings([]);
      }
      await loadOfferings().then(setOfferings);
    }, "ارائه ترمی حذف شد.");
  };

  const saveInstructor = async e => {
    e.preventDefault();
    await run(async () => {
      const body = { ...forms.instructor, universityId: UNIVERSITY_ID };
      if (editing?.kind === "instructor") await api("/api/instructors/" + editing.id, { method: "PUT", body: JSON.stringify(body) });
      else await api("/api/instructors", { method: "POST", body: JSON.stringify(body) });
      resetForm("instructor"); await loadInstructors();
    }, "اطلاعات استاد ذخیره شد.");
  };
  const editInstructor = item => {
    setEditing({ kind: "instructor", id: item.id });
    setForms(x => ({ ...x, instructor: { firstName: item.firstName || "", lastName: item.lastName || "", personnelCode: item.personnelCode || "", phoneNumber: item.phoneNumber || "" } }));
  };
  const deleteInstructor = item => {
    if (!window.confirm("استاد «" + (item.fullName || item.firstName + " " + item.lastName) + "» حذف شود؟ استاد از گروه‌های قبلی جدا خواهد شد.")) return;
    run(async () => {
      await api("/api/instructors/" + item.id, { method: "DELETE" });
      if (editing?.kind === "instructor" && editing.id === item.id) resetForm("instructor");
      await loadInstructors();
    }, "استاد حذف شد.");
  };

  const saveGroup = async e => {
    e.preventDefault();
    if (!selectedOfferingId) { fail(new Error("ابتدا یک ارائه درس انتخاب کنید.")); return; }
    await run(async () => {
      const f = forms.group;
      const body = { groupNumber: Number(f.groupNumber), capacity: Number(f.capacity), instructorId: f.instructorId || null };
      if (editing?.kind === "group") await api("/api/term-course-offering-groups/" + editing.id, { method: "PUT", body: JSON.stringify(body) });
      else await api("/api/term-course-offerings/" + selectedOfferingId + "/groups", { method: "POST", body: JSON.stringify(body) });
      resetForm("group"); setGroups(await loadGroups());
    }, "گروه درسی ذخیره شد.");
  };
  const editGroup = item => {
    setEditing({ kind: "group", id: item.id });
    setForms(x => ({ ...x, group: { groupNumber: item.groupNumber, capacity: item.capacity, instructorId: item.instructorId || "" } }));
  };
  const deleteGroup = id => {
    if (!window.confirm("گروه و تمام جلسات و انتخاب‌واحدهای وابسته به آن حذف شوند؟ این عملیات برگشت‌پذیر نیست.")) return;
    run(async () => {
      await api("/api/term-course-offering-groups/" + id, { method: "DELETE" });
      if (selectedGroupId === id) setSelectedGroupId("");
      setGroups(await loadGroups());
    }, "گروه حذف شد.");
  };
  const saveMeeting = async e => {
    e.preventDefault();
    if (!selectedOfferingId || !selectedGroupId) { fail(new Error("ابتدا گروه درسی را انتخاب کنید.")); return; }
    await run(async () => {
      const f = forms.meeting;
      const body = { dayOfWeek: Number(f.dayOfWeek), startTime: f.startTime, endTime: f.endTime };
      const base = "/api/term-course-offerings/" + selectedOfferingId + "/groups/" + selectedGroupId + "/meetings";
      if (editing?.kind === "meeting") await api(base + "/" + editing.id, { method: "PUT", body: JSON.stringify(body) });
      else await api(base, { method: "POST", body: JSON.stringify(body) });
      resetForm("meeting"); setMeetings(await loadMeetings());
    }, "جلسه کلاسی ذخیره شد.");
  };
  const editMeeting = item => {
    setEditing({ kind: "meeting", id: item.id });
    setForms(x => ({ ...x, meeting: { dayOfWeek: DAY_VALUES.indexOf(item.dayOfWeek), startTime: String(item.startTime).slice(0, 5), endTime: String(item.endTime).slice(0, 5) } }));
  };
  const deleteMeeting = id => {
    if (!window.confirm("این جلسه کلاسی حذف شود؟")) return;
    return run(async () => {
    await api("/api/term-course-offerings/" + selectedOfferingId + "/groups/" + selectedGroupId + "/meetings/" + id, { method: "DELETE" });
    setMeetings(await loadMeetings());
    }, "جلسه حذف شد.");
  };

  const saveRelation = async e => {
    e.preventDefault();
    if (!selectedProgramCourseId || !forms.relation.relatedProgramCourseId) { fail(new Error("هر دو درس را انتخاب کنید.")); return; }
    await run(async () => {
      await api("/api/program-courses/" + selectedProgramCourseId + "/relations", { method: "POST", body: JSON.stringify({ relatedProgramCourseId: forms.relation.relatedProgramCourseId, type: Number(forms.relation.type) }) });
      setForm("relation", { relatedProgramCourseId: "", type: 0 }); setRelations(await loadRelations());
    }, "رابطه آموزشی ثبت شد.");
  };
  const deleteRelation = id => {
    if (!window.confirm("این رابطه پیش‌نیاز/هم‌نیاز حذف شود؟")) return;
    return run(async () => {
    await api("/api/program-courses/" + selectedProgramCourseId + "/relations/" + id, { method: "DELETE" });
    setRelations(await loadRelations());
    }, "رابطه آموزشی حذف شد.");
  };

  const termStatus = term => term.status === 1 || term.status === "Active" ? "فعال" : term.status === 2 || term.status === "Archived" ? "بایگانی‌شده" : "پیش‌نویس";


  if (loading) return <div className="admin-loading">در حال بارگذاری پنل مدیریت...</div>;

  return (
    <div className="admin-page" dir="rtl">
      <header className="admin-header">
        <div><div className="admin-brand">SMART PLANNER</div><h1>مدیریت آموزشی</h1><p>مدیریت بانک دروس، برنامه رشته، ارائه‌های ترمی و زمان‌بندی کلاس‌ها</p></div>
        <div className="admin-header-actions"><a className="admin-back-link" href="/">بازگشت به سامانه دانشجو</a><button type="button" className="admin-logout-btn" onClick={() => { sessionStorage.removeItem("sp_admin_token"); window.location.replace("/admin/login"); }}>خروج از حساب</button></div>
      </header>
      <main className="admin-container">
        <section className="admin-overview">
          <div><span>دروس بانک مرکزی</span><strong>{catalog.length}</strong></div>
          <div><span>دروس برنامه رشته</span><strong>{programCourses.length}</strong></div>
          <div><span>ارائه‌های نیمسال انتخابی</span><strong>{offerings.length}</strong></div>
        </section>
        <div className="admin-toast-stack" aria-live="polite" aria-atomic="true">
          {error && <div className="admin-alert error" role="alert"><span>{error}</span><button type="button" aria-label="بستن اعلان" onClick={() => setError("")}>×</button></div>}
          {success && <div className="admin-alert success" role="status"><span>{success}</span><button type="button" aria-label="بستن اعلان" onClick={() => setSuccess("")}>×</button></div>}
        </div>
        <div className="admin-layout">
          <aside className="admin-sidebar"><h3>بخش‌های مدیریت</h3>{TABS.map(([id, label]) => <button key={id} className={"admin-nav-item " + (tab === id ? "active" : "")} onClick={() => { setTab(id); setSearch(""); }}>{label}</button>)}</aside>
          <section className="admin-content">
            <div className="admin-content-header"><div><h2>{TABS.find(x => x[0] === tab)?.[1]}</h2><p>اطلاعات این بخش مستقیماً در ساختار آموزشی سامانه ثبت می‌شود.</p></div>{tab !== "terms" && tab !== "instructors" && <div className="admin-term-select"><Select label="نیمسال جاری پنل" value={activeTermId} onChange={e => { setActiveTermId(e.target.value); setSelectedOfferingId(""); setSelectedGroupId(""); }}><option value="">انتخاب نیمسال</option>{terms.map(t => <option key={t.id} value={t.id}>{t.code} - {t.title}</option>)}</Select></div>}</div>

            {tab === "terms" && <>
              <form className="admin-form" onSubmit={saveTerm}><h3>{editing?.kind === "term" ? "ویرایش نیمسال" : "ایجاد نیمسال جدید"}</h3><div className="admin-form-grid">
                <Input label="کد نیمسال" value={forms.term.code} onChange={e => setForm("term", { code: e.target.value })} placeholder="4051" maxLength={4} pattern="[0-9]{4}" required />
                <Input label="عنوان نیمسال" value={forms.term.title} onChange={e => setForm("term", { title: e.target.value })} required />
                <Input label="تاریخ شروع" type="date" value={forms.term.startDate} onChange={e => setForm("term", { startDate: e.target.value })} required />
                <Input label="تاریخ پایان" type="date" value={forms.term.endDate} onChange={e => setForm("term", { endDate: e.target.value })} required />
              </div><FormActions editing={editing?.kind === "term"} onCancel={() => resetForm("term")} busy={busy} /></form>
              <div className="admin-list"><h3>نیمسال‌های تعریف‌شده</h3>{terms.length ? terms.map(t => <Item key={t.id} title={t.code + " - " + t.title} detail={termStatus(t) + " | " + t.startDate + " تا " + t.endDate} actions={<><Button variant="secondary" onClick={() => editTerm(t)}>ویرایش</Button><>{termStatus(t) !== "فعال" && <Button variant="success" onClick={() => activateTerm(t.id)}>فعال‌سازی</Button>}<Button variant="danger" onClick={() => deleteTerm(t.id)}>حذف</Button></></>} />) : <Empty />}</div>
            </>}

            {tab === "catalog" && <>
              <form className="admin-form" onSubmit={saveCatalog}><h3>{editing?.kind === "catalog" ? "ویرایش درس بانک مرکزی" : "ثبت درس جدید در بانک مرکزی"}</h3><div className="admin-form-grid">
                <Input label="عنوان فارسی درس" value={forms.catalog.title} onChange={e => setForm("catalog", { title: e.target.value })} required />
                <Input label="عنوان انگلیسی" value={forms.catalog.englishTitle} onChange={e => setForm("catalog", { englishTitle: e.target.value })} />
                {editing?.kind !== "catalog" && <Input label="کد جهانی (اختیاری)" value={forms.catalog.globalCode} onChange={e => setForm("catalog", { globalCode: e.target.value })} />}
                <Input label="توضیحات" value={forms.catalog.description} onChange={e => setForm("catalog", { description: e.target.value })} />
              </div><FormActions editing={editing?.kind === "catalog"} onCancel={() => resetForm("catalog")} busy={busy} /></form>
              <div className="admin-list"><div className="admin-inline-control"><h3>فهرست دروس</h3><input className="admin-input" placeholder="جست‌وجو با عنوان یا کد..." value={search} onChange={e => setSearch(e.target.value)} /></div>{filteredCatalog.length ? filteredCatalog.map(c => <Item key={c.id} title={c.title} detail={(c.englishTitle || "بدون عنوان انگلیسی") + " | " + ((c.codes || []).map(x => x.code).join("، ") || "بدون کد جهانی")} actions={<><Button variant="secondary" onClick={() => editCatalog(c)}>ویرایش</Button><Button variant="danger" onClick={() => deleteCatalog(c)}>حذف</Button></>} />) : <Empty />}</div>
            </>}

            {tab === "program" && <>
              <form className="admin-form" onSubmit={saveProgramCourse}><h3>{editing?.kind === "program" ? "ویرایش درس رشته" : "افزودن درس از بانک مرکزی به رشته"}</h3><div className="admin-form-grid">
                <Select label="درس بانک مرکزی" value={forms.program.catalogCourseId} disabled={editing?.kind === "program"} onChange={e => setForm("program", { catalogCourseId: e.target.value })} required><option value="">انتخاب درس</option>{catalog.map(c => <option key={c.id} value={c.id}>{c.title}</option>)}</Select>
                <Input label="کد درس در این رشته" value={forms.program.localCode} onChange={e => setForm("program", { localCode: e.target.value })} required />
                <Input label="تعداد واحد" type="number" min="0" max="10" value={forms.program.credits} onChange={e => setForm("program", { credits: e.target.value })} required />
                <Select label="نوع درس" value={forms.program.type} onChange={e => setForm("program", { type: e.target.value })}>{TYPES.map((x, i) => <option key={i} value={i}>{x}</option>)}</Select>
                <Select label="وضعیت درس" value={forms.program.isMandatory ? "true" : "false"} onChange={e => setForm("program", { isMandatory: e.target.value === "true" })}><option value="true">اجباری</option><option value="false">اختیاری</option></Select>
                <Input label="ترم پیشنهادی (اختیاری)" type="number" min="1" max="20" value={forms.program.recommendedSemester} onChange={e => setForm("program", { recommendedSemester: e.target.value })} />
              </div><FormActions editing={editing?.kind === "program"} onCancel={() => resetForm("program")} busy={busy} /></form>
              <div className="admin-list"><div className="admin-inline-control"><h3>دروس برنامه آموزشی</h3><input className="admin-input" placeholder="جست‌وجوی کد یا عنوان..." value={search} onChange={e => setSearch(e.target.value)} /></div>{filteredProgramCourses.length ? filteredProgramCourses.map(c => <Item key={c.id} title={c.localCode + " - " + c.catalogTitle} detail={c.credits + " واحد | " + TYPES[c.type] + " | " + (c.isMandatory ? "اجباری" : "اختیاری") + " | " + (c.isActive ? "فعال" : "غیرفعال")} actions={<><Button variant="secondary" onClick={() => editProgramCourse(c)}>ویرایش</Button><Button variant={c.isActive ? "danger" : "success"} onClick={() => toggleProgramCourse(c)}>{c.isActive ? "غیرفعال‌سازی" : "فعال‌سازی"}</Button><Button variant="danger" onClick={() => deleteProgramCourse(c)}>حذف</Button></>} />) : <Empty />}</div>
            </>}

            {tab === "offerings" && <>
              <form className="admin-form" onSubmit={saveOffering}><h3>ارائه درس در نیمسال انتخاب‌شده</h3><div className="admin-form-grid"><Select label="درس برنامه آموزشی" value={forms.offering.programCourseId} onChange={e => setForm("offering", { programCourseId: e.target.value })} required><option value="">انتخاب درس</option>{programCourses.filter(c => c.isActive && !offerings.some(o => o.programCourseId === c.id)).map(c => <option key={c.id} value={c.id}>{c.localCode} - {c.catalogTitle}</option>)}</Select></div><FormActions editing={false} busy={busy} /></form>
              <div className="admin-list"><h3>دروس ارائه‌شده در {activeTerm?.title || "نیمسال انتخابی"}</h3>{offerings.length ? offerings.map(o => <Item key={o.id} title={o.localCode + " - " + o.courseTitle} detail={o.credits + " واحد | " + o.groupsCount + " گروه | " + (o.isActive ? "فعال" : "غیرفعال")} actions={<><Button variant="secondary" onClick={() => { setSelectedOfferingId(o.id); setTab("groups"); }}>مدیریت گروه‌ها</Button><Button variant={o.isActive ? "danger" : "success"} onClick={() => toggleOffering(o)}>{o.isActive ? "غیرفعال‌سازی" : "فعال‌سازی"}</Button><Button variant="danger" onClick={() => deleteOffering(o)}>حذف</Button></>} />) : <Empty>برای این نیمسال هنوز ارائه‌ای ثبت نشده است.</Empty>}</div>
            </>}

            {tab === "groups" && <>
              <div className="admin-form"><h3>انتخاب ارائه درس</h3><Select label="درس ارائه‌شده" value={selectedOfferingId} onChange={e => { setSelectedOfferingId(e.target.value); setSelectedGroupId(""); resetForm("group"); resetForm("meeting"); }}><option value="">انتخاب ارائه</option>{offerings.map(o => <option key={o.id} value={o.id}>{o.localCode} - {o.courseTitle}</option>)}</Select></div>
              {selectedOffering && <><form className="admin-form" onSubmit={saveGroup}><h3>{editing?.kind === "group" ? "ویرایش گروه" : "ایجاد گروه برای " + selectedOffering.courseTitle}</h3><div className="admin-form-grid">
                <Input label="شماره گروه" type="number" min="1" max="999" value={forms.group.groupNumber} onChange={e => setForm("group", { groupNumber: e.target.value })} required />
                <Input label="ظرفیت" type="number" min="0" max="500" value={forms.group.capacity} onChange={e => setForm("group", { capacity: e.target.value })} required />
                <Select label="استاد گروه" value={forms.group.instructorId} onChange={e => setForm("group", { instructorId: e.target.value })}><option value="">بدون استاد</option>{instructors.map(i => <option key={i.id} value={i.id}>{i.fullName || (i.firstName + " " + i.lastName)}</option>)}</Select>
              </div><FormActions editing={editing?.kind === "group"} onCancel={() => resetForm("group")} busy={busy} /></form>
              <div className="admin-list"><h3>گروه‌های این ارائه</h3>{groups.length ? groups.map(g => <Item key={g.id} title={"گروه " + g.groupNumber} detail={"ظرفیت " + g.capacity + " نفر | " + (g.instructor?.fullName || "استاد تعیین نشده") + " | " + (g.meetings?.length || 0) + " جلسه"} actions={<><Button variant="secondary" onClick={() => { setSelectedGroupId(g.id); setTab("groups"); }}>جلسات</Button><Button variant="secondary" onClick={() => editGroup(g)}>ویرایش</Button><Button variant="danger" onClick={() => deleteGroup(g.id)}>حذف</Button></>} />) : <Empty>برای این ارائه هنوز گروهی تعریف نشده است.</Empty>}</div>
              {selectedGroup && <><form className="admin-form" onSubmit={saveMeeting}><h3>{editing?.kind === "meeting" ? "ویرایش جلسه" : "افزودن جلسه به گروه " + selectedGroup.groupNumber}</h3><div className="admin-form-grid">
                <Select label="روز هفته" value={forms.meeting.dayOfWeek} onChange={e => setForm("meeting", { dayOfWeek: e.target.value })}>{DAY_VALUES.map((d, i) => <option key={d} value={i}>{DAYS[i]}</option>)}</Select>
                <Input label="ساعت شروع" type="time" value={forms.meeting.startTime} onChange={e => setForm("meeting", { startTime: e.target.value })} required />
                <Input label="ساعت پایان" type="time" value={forms.meeting.endTime} onChange={e => setForm("meeting", { endTime: e.target.value })} required />
              </div><FormActions editing={editing?.kind === "meeting"} onCancel={() => resetForm("meeting")} busy={busy} /></form>
              <div className="admin-list"><div className="admin-inline-control"><h3>جلسات گروه {selectedGroup.groupNumber}</h3><Select label="گروه انتخابی" value={selectedGroupId} onChange={e => setSelectedGroupId(e.target.value)}>{groups.map(g => <option key={g.id} value={g.id}>گروه {g.groupNumber}</option>)}</Select></div>{meetings.length ? meetings.map(m => <Item key={m.id} title={(DAYS[DAY_VALUES.indexOf(m.dayOfWeek)] || m.dayOfWeek) + " | " + String(m.startTime).slice(0, 5) + " تا " + String(m.endTime).slice(0, 5)} detail="جلسه کلاسی" actions={<><Button variant="secondary" onClick={() => editMeeting(m)}>ویرایش</Button><Button variant="danger" onClick={() => deleteMeeting(m.id)}>حذف</Button></>} />) : <Empty>برای این گروه جلسه‌ای ثبت نشده است.</Empty>}</div></>}
              </>}
            </>}

            {tab === "instructors" && <>
              <form className="admin-form" onSubmit={saveInstructor}><h3>{editing?.kind === "instructor" ? "ویرایش استاد" : "ثبت استاد جدید"}</h3><div className="admin-form-grid">
                <Input label="نام" value={forms.instructor.firstName} onChange={e => setForm("instructor", { firstName: e.target.value })} required />
                <Input label="نام خانوادگی" value={forms.instructor.lastName} onChange={e => setForm("instructor", { lastName: e.target.value })} required />
                <Input label="کد پرسنلی" value={forms.instructor.personnelCode} onChange={e => setForm("instructor", { personnelCode: e.target.value })} />
                <Input label="شماره تماس" value={forms.instructor.phoneNumber} onChange={e => setForm("instructor", { phoneNumber: e.target.value })} />
              </div><FormActions editing={editing?.kind === "instructor"} onCancel={() => resetForm("instructor")} busy={busy} /></form>
              <div className="admin-list"><h3>فهرست استادان</h3>{instructors.length ? instructors.map(i => <Item key={i.id} title={i.fullName || (i.firstName + " " + i.lastName)} detail={"کد پرسنلی: " + (i.personnelCode || "ثبت نشده") + " | " + (i.phoneNumber || "بدون شماره تماس")} actions={<><Button variant="secondary" onClick={() => editInstructor(i)}>ویرایش</Button><Button variant="danger" onClick={() => deleteInstructor(i)}>حذف</Button></>} />) : <Empty />}</div>
            </>}

            {tab === "relations" && <>
              <div className="admin-form"><h3>انتخاب درس اصلی</h3><Select label="درس برنامه آموزشی" value={selectedProgramCourseId} onChange={e => setSelectedProgramCourseId(e.target.value)}><option value="">انتخاب درس</option>{programCourses.map(c => <option key={c.id} value={c.id}>{c.localCode} - {c.catalogTitle}</option>)}</Select></div>
              {selectedProgramCourse && <><form className="admin-form" onSubmit={saveRelation}><h3>تعریف پیش‌نیاز یا هم‌نیاز برای {selectedProgramCourse.localCode}</h3><div className="admin-form-grid">
                <Select label="درس مرتبط" value={forms.relation.relatedProgramCourseId} onChange={e => setForm("relation", { relatedProgramCourseId: e.target.value })} required><option value="">انتخاب درس مرتبط</option>{programCourses.filter(c => c.id !== selectedProgramCourseId).map(c => <option key={c.id} value={c.id}>{c.localCode} - {c.catalogTitle}</option>)}</Select>
                <Select label="نوع رابطه" value={forms.relation.type} onChange={e => setForm("relation", { type: e.target.value })}><option value="0">پیش‌نیاز</option><option value="1">هم‌نیاز</option></Select>
              </div><FormActions editing={false} busy={busy} /></form>
              <div className="admin-list"><h3>روابط ثبت‌شده</h3>{relations.length ? relations.map(r => <Item key={r.id} title={(r.type === 0 ? "پیش‌نیاز: " : "هم‌نیاز: ") + (r.relatedCourse?.localCode || "درس مرتبط")} detail={(r.relatedCourse?.title || "") + " | " + (r.relatedCourse?.credits ?? "") + " واحد"} actions={<Button variant="danger" onClick={() => deleteRelation(r.id)}>حذف رابطه</Button>} />) : <Empty>برای این درس رابطه‌ای ثبت نشده است.</Empty>}</div></>}
            </>}
          </section>
        </div>
        <footer className="admin-footer">Smart Planner · پنل مدیریت آموزشی</footer>
      </main>
    </div>
  );
}
