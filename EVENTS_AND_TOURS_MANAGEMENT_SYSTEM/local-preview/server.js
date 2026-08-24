"use strict";

/**
 * Local preview harness for Scenery Events and Tours.
 * Serves the real frontend and a compatible API so the product can be
 * exercised when the .NET SDK / MySQL stack is unavailable.
 * This is not a replacement for LegacySummit.API.
 */

const express = require("express");
const cors = require("cors");
const multer = require("multer");
const bcrypt = require("bcryptjs");
const jwt = require("jsonwebtoken");
const QRCode = require("qrcode");
const crypto = require("crypto");
const fs = require("fs");
const path = require("path");

const PORT = Number(process.env.PORT || 3000);
const JWT_SECRET = process.env.JWT_SECRET || "local-preview-jwt-secret-key-32chars!!";
const QR_KEY = Buffer.from(process.env.QR_SIGNING_KEY || JWT_SECRET);
const SETUP_CODE = process.env.BOOTSTRAP_SETUP_CODE || "LOCAL-SETUP-2026";
const FRONTEND = path.resolve(__dirname, "../LegacySummitFrontend");
const VENDOR = path.resolve(__dirname, "vendor");

const STAFF = ["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector", "CheckInStaff"];
const APPROVER_ROLES = ["SystemAdmin", "EventsTeam", "Finance", "GeneralManager", "ManagingDirector"];
const ACTIVE_REQUEST = ["awaiting_payment", "payment_submitted", "underpaid", "overpaid_review", "pending_approval", "approved", "ticket_issued", "checked_in"];
const COUNTS_PAYMENT = ["submitted", "underpaid", "overpaid_review", "provider_verified", "approved"];

const upload = multer({ storage: multer.memoryStorage(), limits: { fileSize: 6 * 1024 * 1024 } });
const app = express();
app.disable("x-powered-by");
app.use(cors({ origin: true, allowedHeaders: ["Content-Type", "Authorization"], methods: ["GET", "POST", "PUT", "DELETE", "OPTIONS"] }));
app.use(express.json({ limit: "8mb" }));
app.use(express.urlencoded({ extended: true }));

const ids = { user: 1, attendee: 1, event: 1, ticketType: 1, paymentMethod: 1, approver: 1, request: 1, payment: 1, proof: 1, ticket: 1, approval: 1, checkin: 1, evaluation: 1, audit: 1, notification: 1, work: 1, discount: 1, funding: 1, credit: 1 };
const db = {
  users: [], attendees: [], events: [], ticketTypes: [], paymentMethods: [], approvers: [],
  requests: [], payments: [], proofs: [], tickets: [], approvals: [], checkins: [],
  evaluations: [], audits: [], notifications: [], workItems: [], discounts: [],
  contributions: [], credits: [], settings: {},
};

function now() { return new Date().toISOString(); }
function next(kind) { return ids[kind]++; }
function hashPassword(value) { return bcrypt.hashSync(value, 10); }
function verifyPassword(value, hash) { return bcrypt.compareSync(value, hash); }
function tokenFor(user) {
  return jwt.sign({ sub: String(user.userId), name: user.fullName, email: user.email, role: user.role }, JWT_SECRET, { expiresIn: "8h" });
}
function authResponse(user, attendeeId = null) {
  return { token: tokenFor(user), expiresInSeconds: 28800, user: { userId: user.userId, username: user.username, email: user.email, fullName: user.fullName, phone: user.phone, role: user.role, attendeeId } };
}
function alphabetCode(length) {
  const alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
  const bytes = crypto.randomBytes(length);
  return Array.from(bytes, (b) => alphabet[b % alphabet.length]).join("");
}
function signTicket(ticket) {
  const body = `SET${ticket.qrVersion || 1}:${ticket.ticketNumber}`;
  const sig = crypto.createHmac("sha256", QR_KEY).update(body).digest("hex").slice(0, 24).toUpperCase();
  return `${body}:${sig}`;
}
function validateTicketPayload(payload) {
  if (!payload) return null;
  const parts = String(payload).trim().split(":");
  if (parts.length === 1) return parts[0];
  if (parts.length !== 3 || (!parts[0].startsWith("SET") && !parts[0].startsWith("LLS"))) return null;
  const body = `${parts[0]}:${parts[1]}`;
  const expected = crypto.createHmac("sha256", QR_KEY).update(body).digest("hex").slice(0, 24).toUpperCase();
  if (expected !== parts[2].toUpperCase()) return null;
  return parts[1];
}
function writeAudit(actor, action, entityType, entityId, summary, metadata) {
  db.audits.unshift({
    auditLogId: next("audit"),
    actorUserId: actor?.userId ?? null,
    actorName: actor?.fullName || "system",
    actorRole: actor?.role || "system",
    action, entityType, entityId: String(entityId ?? ""),
    summary, metadataJson: JSON.stringify(metadata || {}),
    ipAddress: "", createdAt: now(),
  });
}
function publicProfile() {
  return db.settings.publicProfile || {
    businessName: "Scenery Events and Tours",
    hospitalityBrand: "Scenery Guesthouse",
    countries: ["Lesotho", "South Africa", "Botswana", "Eswatini", "Namibia", "Zimbabwe", "United Kingdom", "United States", "Other"],
    organizations: ["Private company", "Government / public service", "NGO / nonprofit", "Academic institution", "Entrepreneur / startup", "Self-employed", "Student / learner", "Other"],
    positions: ["Founder / owner", "Director", "General manager", "Manager", "Professional / specialist", "Consultant", "Student / learner", "Other"],
    systemSupportPhone: "+26659462702",
    systemSupportEmail: "it@scenery.co.ls",
    eventEnquiriesPhone: "+26663791289",
    eventEnquiriesEmail: "events@scenery.co.ls",
  };
}

function seed() {
  const created = now();
  const admin = { userId: next("user"), username: "admin", email: "admin@scenery.co.ls", fullName: "System Administrator", phone: "+26659462702", passwordHash: hashPassword("AdminPass123!"), role: "SystemAdmin", isActive: true, createdAt: created, lastLoginAt: null };
  const finance = { userId: next("user"), username: "finance", email: "finance@scenery.co.ls", fullName: "Finance Officer", phone: "+26663791289", passwordHash: hashPassword("FinancePass123!"), role: "Finance", isActive: true, createdAt: created, lastLoginAt: null };
  const eventsTeam = { userId: next("user"), username: "events", email: "events.ops@scenery.co.ls", fullName: "Events Coordinator", phone: "+26663791289", passwordHash: hashPassword("EventsPass123!"), role: "EventsTeam", isActive: true, createdAt: created, lastLoginAt: null };
  const checkin = { userId: next("user"), username: "checkin", email: "checkin@scenery.co.ls", fullName: "Gate Staff", phone: "+26663791289", passwordHash: hashPassword("CheckinPass123!"), role: "CheckInStaff", isActive: true, createdAt: created, lastLoginAt: null };
  const client = { userId: next("user"), username: "attendee@scenery.co.ls", email: "attendee@scenery.co.ls", fullName: "Thabo Mokoena", phone: "+26658000001", passwordHash: hashPassword("Attendee123!"), role: "Client", isActive: true, createdAt: created, lastLoginAt: null };
  db.users.push(admin, finance, eventsTeam, checkin, client);

  const attendee = {
    attendeeId: next("attendee"), userId: client.userId, firstName: "Thabo", lastName: "Mokoena",
    email: client.email, phone: client.phone, organization: "Private company", position: "Manager",
    country: "Lesotho", attendeeTypeId: 1, registrationNumber: `ATT-${new Date().getFullYear()}-${alphabetCode(8)}`,
    status: "pending", registrationDate: created, ageGroup: "26-35", gender: "Male",
  };
  db.attendees.push(attendee);

  const start = new Date(); start.setDate(start.getDate() + 21);
  const end = new Date(start); end.setHours(end.getHours() + 8);
  const salesOpen = new Date(); salesOpen.setDate(salesOpen.getDate() - 7);
  const salesClose = new Date(start); salesClose.setDate(salesClose.getDate() - 1);
  const checkOpen = new Date(start); checkOpen.setHours(checkOpen.getHours() - 2);
  const checkClose = new Date(end); checkClose.setHours(checkClose.getHours() + 2);

  const event = {
    eventId: next("event"),
    eventName: "Legacy Leadership Summit 2026",
    description: "Annual flagship gathering for leaders, partners and guests of Scenery Events and Tours in Maseru.",
    venue: "Scenery Guesthouse, Maseru",
    venueAddress: "Maseru, Lesotho",
    venueLatitude: -29.31, venueLongitude: 27.48,
    startDate: start.toISOString(), endDate: end.toISOString(),
    salesOpenAt: salesOpen.toISOString(), salesCloseAt: salesClose.toISOString(),
    capacity: 200, status: "published", currency: "LSL", approvalMode: "manual",
    requiredApprovals: 1, reservationMinutes: 1440, mobileCheckInEnabled: true,
    mobileCheckInOpenAt: checkOpen.toISOString(), mobileCheckInCloseAt: checkClose.toISOString(),
    checkInRadiusMeters: 250, selfieRequired: true, locationRequired: true,
    evaluationEnabled: true, evaluationOpenAt: end.toISOString(), evaluationCloseAt: new Date(end.getTime() + 14 * 86400000).toISOString(),
    isLegacyArchive: false, contactEmail: "events@scenery.co.ls", contactPhone: "+26663791289",
    createdByUserId: admin.userId, createdAt: created, updatedAt: created,
  };
  db.events.push(event);
  db.ticketTypes.push(
    { eventTicketTypeId: next("ticketType"), eventId: event.eventId, name: "General", description: "Standard conference access", benefits: "Sessions, lunch, networking", price: 250, capacity: 150, isActive: true, sortOrder: 0 },
    { eventTicketTypeId: next("ticketType"), eventId: event.eventId, name: "VIP", description: "Priority seating and reception", benefits: "All general benefits plus VIP reception", price: 550, capacity: 40, isActive: true, sortOrder: 1 },
    { eventTicketTypeId: next("ticketType"), eventId: event.eventId, name: "VVIP", description: "Host table and partner lounge", benefits: "All VIP benefits plus host table", price: 1500, capacity: 10, isActive: true, sortOrder: 2 }
  );
  db.paymentMethods.push({
    eventPaymentMethodId: next("paymentMethod"), eventId: event.eventId, methodType: "bank_transfer",
    displayName: "Standard Bank transfer", instructions: "Use the payment reference exactly as shown. Upload the bank proof after paying.",
    accountName: "Scenery Travel and Tours", accountIdentifier: "014567890", bankName: "Standard Lesotho Bank",
    branchCode: "060667", merchantCode: "", isAutomated: false, isConfigured: false, isActive: true, sortOrder: 0,
  });
  db.approvers.push({ eventApproverId: next("approver"), eventId: event.eventId, userId: finance.userId, approverRole: "Finance", approvalLevel: 1, isPrimary: true, isActive: true });
  db.settings.publicProfile = publicProfile();
  writeAudit(null, "preview.seed", "System", "local", "Local preview data seeded.");
}

seed();

function fail(res, status, message, extra = {}) {
  return res.status(status).json({ message, ...extra });
}
function parseAuth(req) {
  const header = req.headers.authorization || "";
  const raw = header.startsWith("Bearer ") ? header.slice(7) : null;
  if (!raw) return null;
  try {
    const payload = jwt.verify(raw, JWT_SECRET);
    const user = db.users.find((u) => u.userId === Number(payload.sub));
    if (!user || !user.isActive) return null;
    return user;
  } catch {
    return null;
  }
}
function requireAuth(roles) {
  return (req, res, next) => {
    const user = parseAuth(req);
    if (!user) return fail(res, 401, "Unauthorized.");
    if (roles?.length && !roles.includes(user.role)) return fail(res, 403, "Forbidden.");
    req.user = user;
    next();
  };
}

function eventTicketTypes(eventId) { return db.ticketTypes.filter((t) => t.eventId === eventId).sort((a, b) => a.sortOrder - b.sortOrder); }
function eventMethods(eventId) { return db.paymentMethods.filter((m) => m.eventId === eventId).sort((a, b) => a.sortOrder - b.sortOrder); }
function eventApprovers(eventId) {
  return db.approvers.filter((a) => a.eventId === eventId && a.isActive).sort((a, b) => a.approvalLevel - b.approvalLevel).map((a) => {
    const user = db.users.find((u) => u.userId === a.userId);
    return { ...a, userName: user?.fullName || null };
  });
}
function requestPayments(requestId) {
  return db.payments.filter((p) => p.ticketRequestId === requestId).sort((a, b) => new Date(b.paymentDate) - new Date(a.paymentDate));
}
function attendeeByUser(userId) { return db.attendees.find((a) => a.userId === userId); }
function publicEventShape(event) {
  const types = eventTicketTypes(event.eventId).filter((t) => t.isActive);
  const registered = db.requests.filter((r) => r.eventId === event.eventId && !["cancelled", "expired", "rejected"].includes(r.status)).length;
  return {
    eventId: event.eventId, eventName: event.eventName, description: event.description, venue: event.venue,
    venueAddress: event.venueAddress, venueLatitude: event.venueLatitude, venueLongitude: event.venueLongitude,
    startDate: event.startDate, endDate: event.endDate, salesOpenAt: event.salesOpenAt, salesCloseAt: event.salesCloseAt,
    capacity: event.capacity, currency: event.currency, mobileCheckInEnabled: event.mobileCheckInEnabled,
    mobileCheckInOpenAt: event.mobileCheckInOpenAt, mobileCheckInCloseAt: event.mobileCheckInCloseAt,
    evaluationEnabled: event.evaluationEnabled, evaluationOpenAt: event.evaluationOpenAt, evaluationCloseAt: event.evaluationCloseAt,
    contactEmail: event.contactEmail, contactPhone: event.contactPhone, registered,
    ticketTypes: types.map((t) => ({
      eventTicketTypeId: t.eventTicketTypeId, name: t.name, description: t.description, benefits: t.benefits, price: t.price, capacity: t.capacity,
      reserved: db.requests.filter((r) => r.eventTicketTypeId === t.eventTicketTypeId && !["cancelled", "expired", "rejected"].includes(r.status)).length,
    })),
    paymentMethods: eventMethods(event.eventId).filter((m) => m.isActive).map((m) => ({
      eventPaymentMethodId: m.eventPaymentMethodId, methodType: m.methodType, displayName: m.displayName, instructions: m.instructions,
      accountName: m.accountName, accountIdentifier: m.accountIdentifier, bankName: m.bankName, branchCode: m.branchCode,
      merchantCode: m.merchantCode, isAutomated: m.isAutomated, isConfigured: m.isConfigured,
    })),
  };
}
function staffEventShape(event) {
  const attendances = db.requests.filter((r) => r.eventId === event.eventId && r.ticketId);
  return {
    ...event,
    registrations: attendances.length,
    issuedTickets: attendances.filter((r) => r.status !== "cancelled").length,
    checkedIn: db.checkins.filter((c) => c.eventId === event.eventId).length,
    checkinEvidence: db.checkins.filter((c) => c.eventId === event.eventId).length,
    evaluations: db.evaluations.filter((e) => e.eventId === event.eventId).length,
    externalScans: 0,
    ticketTypes: eventTicketTypes(event.eventId),
    paymentMethods: eventMethods(event.eventId),
    approvers: eventApprovers(event.eventId),
  };
}
function queueShape(request) {
  const event = db.events.find((e) => e.eventId === request.eventId);
  const type = db.ticketTypes.find((t) => t.eventTicketTypeId === request.eventTicketTypeId);
  const attendee = db.attendees.find((a) => a.attendeeId === request.attendeeId) || { firstName: "", lastName: "", email: "", phone: "", attendeeId: 0 };
  const ticket = db.tickets.find((t) => t.ticketRequestId === request.ticketRequestId);
  const approvals = db.approvals.filter((a) => a.ticketRequestId === request.ticketRequestId);
  return {
    ticketRequestId: request.ticketRequestId, requestNumber: request.requestNumber, paymentReference: request.paymentReference,
    status: request.status, rejectionReason: request.rejectionReason, allocationType: request.allocationType,
    listPrice: request.listPrice, discountAmount: request.discountAmount, creditAmount: request.creditAmount,
    amountDue: request.amountDue, currency: request.currency, allocationReason: request.allocationReason,
    requestedAt: request.requestedAt, reservationExpiresAt: request.reservationExpiresAt,
    eventInfo: { eventId: event.eventId, eventName: event.eventName, requiredApprovals: event.requiredApprovals },
    ticketType: type?.name,
    attendee: { attendeeId: attendee.attendeeId, firstName: attendee.firstName, lastName: attendee.lastName, email: attendee.email, phone: attendee.phone },
    payments: requestPayments(request.ticketRequestId).map((p) => ({
      paymentId: p.paymentId, amount: p.amount, amountDue: p.amountDue, currency: p.currency, paymentMethod: p.paymentMethod,
      status: p.status, providerTransactionId: p.providerTransactionId, paymentDate: p.paymentDate,
      proofCount: db.proofs.filter((x) => x.paymentId === p.paymentId).length,
    })),
    approvals: approvals.map((a) => ({
      approvalRecordId: a.approvalRecordId, decision: a.decision, approvalLevel: a.approvalLevel, notes: a.notes, createdAt: a.createdAt,
      actor: db.users.find((u) => u.userId === a.actorUserId)?.fullName || "Unknown",
    })),
    ticket: ticket ? { ticketNumber: ticket.ticketNumber, status: ticket.status } : null,
  };
}
function issueTicket(request, approvedByUserId) {
  const existing = db.tickets.find((t) => t.ticketRequestId === request.ticketRequestId);
  if (existing) return existing;
  const event = db.events.find((e) => e.eventId === request.eventId);
  const type = db.ticketTypes.find((t) => t.eventTicketTypeId === request.eventTicketTypeId);
  const attendee = db.attendees.find((a) => a.attendeeId === request.attendeeId);
  if (attendee) attendee.status = "confirmed";
  const year = new Date(event.startDate).getFullYear();
  const ticket = {
    ticketId: next("ticket"), ticketRequestId: request.ticketRequestId,
    ticketNumber: `SET-${year}-${alphabetCode(10)}`, status: "issued", qrVersion: 1,
    issuedAt: now(), checkedInAt: null, sentEmailAt: null, sentWhatsAppAt: null, printCount: 0, voidedAt: null, voidReason: "",
  };
  db.tickets.push(ticket);
  request.status = "ticket_issued";
  request.approvedAt = now();
  request.approvedByUserId = approvedByUserId;
  request.updatedAt = now();
  request.ticketId = ticket.ticketId;
  if (request.discountCodeId) {
    const discount = db.discounts.find((d) => d.discountCodeId === request.discountCodeId);
    if (discount) discount.timesUsed += 1;
  }
  db.notifications.push(
    { notificationLogId: next("notification"), ticketId: ticket.ticketId, ticketRequestId: request.ticketRequestId, channel: "email", recipient: attendee?.email || "", templateName: "approved_ticket", status: "pending_configuration", createdAt: now(), sentAt: null, providerMessageId: null, errorMessage: null },
    { notificationLogId: next("notification"), ticketId: ticket.ticketId, ticketRequestId: request.ticketRequestId, channel: "whatsapp", recipient: attendee?.phone || "", templateName: "approved_ticket", status: "pending_configuration", createdAt: now(), sentAt: null, providerMessageId: null, errorMessage: null }
  );
  return ticket;
}
function canApproveEvent(user, eventId) {
  if (user.role === "SystemAdmin") return true;
  return db.approvers.some((a) => a.eventId === eventId && a.isActive && (a.userId === user.userId || a.approverRole === user.role));
}
function submittedTotal(requestId) {
  return requestPayments(requestId).filter((p) => COUNTS_PAYMENT.includes(p.status))
    .reduce((sum, p) => sum + Math.max(0, p.amount - (p.refundedAmount || 0) - (p.chargebackAmount || 0)), 0);
}
function jpegOrPngOrPdf(buffer, contentType) {
  const type = (contentType || "").toLowerCase();
  if (type === "image/jpeg") return buffer[0] === 0xff && buffer[1] === 0xd8 && buffer[2] === 0xff;
  if (type === "image/png") return buffer.slice(0, 8).equals(Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]));
  if (type === "application/pdf") return buffer.slice(0, 5).equals(Buffer.from("%PDF-"));
  return false;
}
function distanceMeters(lat1, lon1, lat2, lon2) {
  const toRad = (d) => (d * Math.PI) / 180;
  const r = 6371000;
  const dPhi = toRad(lat2 - lat1);
  const dLambda = toRad(lon2 - lon1);
  const a = Math.sin(dPhi / 2) ** 2 + Math.cos(toRad(lat1)) * Math.cos(toRad(lat2)) * Math.sin(dLambda / 2) ** 2;
  return r * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
}

// ---------- Auth ----------
app.get("/api/Auth/setup-status", (_req, res) => {
  res.json({ setupRequired: !db.users.some((u) => u.role === "SystemAdmin"), setupCodeConfigured: Boolean(SETUP_CODE) });
});
app.post("/api/Auth/bootstrap-admin", (req, res) => {
  if (db.users.some((u) => u.role === "SystemAdmin")) return fail(res, 409, "System administration has already been configured.");
  if (req.body.setupCode !== SETUP_CODE) return fail(res, 401, "The one-time setup code is incorrect.");
  const user = {
    userId: next("user"), username: String(req.body.username || "").trim(), email: String(req.body.email || "").trim().toLowerCase(),
    fullName: String(req.body.fullName || "").trim(), phone: String(req.body.phone || "").trim(),
    passwordHash: hashPassword(req.body.password), role: "SystemAdmin", isActive: true, createdAt: now(), lastLoginAt: now(),
  };
  db.users.push(user);
  writeAudit(user, "system.bootstrap", "User", user.userId, "Initial administrator created.");
  res.json(authResponse(user));
});
app.post("/api/Auth/client-register", (req, res) => {
  const email = String(req.body.email || "").trim().toLowerCase();
  if (db.users.some((u) => u.email === email)) return fail(res, 409, "An account already exists for this email address.");
  if (!req.body.password || String(req.body.password).length < 10) return fail(res, 400, "Password must be at least 10 characters.");
  const user = {
    userId: next("user"), username: email, email,
    fullName: `${String(req.body.firstName || "").trim()} ${String(req.body.lastName || "").trim()}`.trim(),
    phone: String(req.body.phone || "").trim(), passwordHash: hashPassword(req.body.password),
    role: "Client", isActive: true, createdAt: now(), lastLoginAt: now(),
  };
  db.users.push(user);
  writeAudit(user, "client.register", "User", user.userId, `Client account created for ${email}.`);
  res.json(authResponse(user));
});
app.post("/api/Auth/login", (req, res) => {
  const identifier = String(req.body.usernameOrEmail || "").trim().toLowerCase();
  const user = db.users.find((u) => u.username.toLowerCase() === identifier || u.email.toLowerCase() === identifier);
  if (!user || !user.isActive || !verifyPassword(req.body.password || "", user.passwordHash)) {
    return fail(res, 401, "Invalid username/email or password.");
  }
  user.lastLoginAt = now();
  writeAudit(user, "auth.login", "User", user.userId, "User signed in.");
  const attendee = attendeeByUser(user.userId);
  res.json(authResponse(user, attendee?.attendeeId ?? null));
});
app.get("/api/Auth/me", requireAuth(), (req, res) => {
  const a = attendeeByUser(req.user.userId);
  res.json({
    userId: req.user.userId, username: req.user.username, email: req.user.email, fullName: req.user.fullName,
    phone: req.user.phone, role: req.user.role, isActive: req.user.isActive,
    attendee: a ? { attendeeId: a.attendeeId, firstName: a.firstName, lastName: a.lastName, email: a.email, phone: a.phone, organization: a.organization, position: a.position, country: a.country, ageGroup: a.ageGroup, gender: a.gender } : null,
  });
});

// ---------- Health / config ----------
app.get("/api/health", (_req, res) => res.json({ status: "healthy", database: "preview-memory", checkedAt: now() }));
app.get("/api/SystemConfiguration/public", (_req, res) => res.json(publicProfile()));
app.get("/api/SystemConfiguration", requireAuth(["SystemAdmin"]), (_req, res) => {
  res.json({
    publicProfile: publicProfile(),
    integrations: { aiAssistant: false, emailDelivery: false, whatsappDelivery: false, automatedPayments: false },
    legacyArchive: null,
    roleAccess: [
      { role: "SystemAdmin", responsibility: "Identity, permissions, integrations, configuration and system oversight", access: "All modules; audited emergency intervention" },
      { role: "EventsTeam", responsibility: "Plan, publish and operate events", access: "Events, attendees, check-in, communication and operational reports" },
      { role: "Finance", responsibility: "Payment verification, reconciliation and approvals", access: "Finance, approval evidence, attendees and financial reports" },
      { role: "InternalAuditor", responsibility: "Independent assurance", access: "Read-only operational and financial records" },
      { role: "GeneralManager", responsibility: "Delivery oversight and exception decisions", access: "Executive dashboard, events, approvals and reports" },
      { role: "ManagingDirector", responsibility: "Portfolio strategy and high-value decisions", access: "Executive dashboard, events, approvals and reports" },
      { role: "CheckInStaff", responsibility: "Admission at assigned events", access: "Check-in operations only" },
      { role: "Client", responsibility: "Manage own event journey", access: "Own profile, requests, payments, tickets, check-in and evaluations" },
    ],
  });
});
app.put("/api/SystemConfiguration/public-profile", requireAuth(["SystemAdmin"]), (req, res) => {
  const dto = req.body || {};
  if (!dto.businessName || !dto.eventEnquiriesPhone || !dto.eventEnquiriesEmail || !dto.systemSupportPhone || !dto.systemSupportEmail) {
    return fail(res, 400, "Business name, both contact groups and registration option lists are required.");
  }
  db.settings.publicProfile = {
    businessName: String(dto.businessName).trim(), hospitalityBrand: String(dto.hospitalityBrand || "").trim(),
    countries: dto.countries || [], organizations: dto.organizations || [], positions: dto.positions || [],
    systemSupportPhone: String(dto.systemSupportPhone).trim(), systemSupportEmail: String(dto.systemSupportEmail).trim(),
    eventEnquiriesPhone: String(dto.eventEnquiriesPhone).trim(), eventEnquiriesEmail: String(dto.eventEnquiriesEmail).trim(),
  };
  writeAudit(req.user, "configuration.update", "SystemSetting", "public.profile", "Updated public configuration.");
  res.json({ message: "Configuration saved. Event enquiries and system support now use their assigned contacts." });
});

// ---------- Events ----------
app.get("/api/Events/public", (_req, res) => {
  const t = Date.now();
  const items = db.events.filter((e) => e.status === "published" &&
    (!e.salesOpenAt || new Date(e.salesOpenAt).getTime() <= t) &&
    (!e.salesCloseAt || new Date(e.salesCloseAt).getTime() >= t));
  res.json(items.map(publicEventShape));
});
app.get("/api/Events", requireAuth([...STAFF]), (_req, res) => res.json(db.events.map(staffEventShape)));
app.get("/api/Events/:id/operations", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const event = db.events.find((e) => e.eventId === Number(req.params.id));
  if (!event) return fail(res, 404, "Event not found.");
  const canSeeContacts = ["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor"].includes(req.user.role);
  const related = db.requests.filter((r) => r.eventId === event.eventId && r.ticketId);
  const attendees = related.map((r) => {
    const a = db.attendees.find((x) => x.attendeeId === r.attendeeId) || {};
    const ticket = db.tickets.find((t) => t.ticketId === r.ticketId);
    const type = db.ticketTypes.find((t) => t.eventTicketTypeId === r.eventTicketTypeId);
    return {
      eventAttendanceId: r.ticketRequestId, attendeeId: a.attendeeId, name: `${a.firstName || ""} ${a.lastName || ""}`.trim(),
      email: canSeeContacts ? a.email : null, phone: canSeeContacts ? a.phone : null,
      organization: a.organization, position: a.position, country: a.country,
      ticketType: type?.name, status: ticket?.status === "checked_in" ? "attended" : "approved",
      source: "approved_ticket", registeredAt: r.requestedAt, checkedInAt: ticket?.checkedInAt,
      evaluationSubmitted: db.evaluations.some((v) => v.eventId === event.eventId && v.attendeeId === a.attendeeId),
    };
  });
  const evaluationRows = db.evaluations.filter((e) => e.eventId === event.eventId);
  const attended = attendees.filter((a) => a.status === "attended").length;
  res.json({
    eventInfo: event,
    metrics: {
      registrations: attendees.length, attended, checkinEvidence: db.checkins.filter((c) => c.eventId === event.eventId).length,
      externalScans: 0, evaluations: evaluationRows.length,
      attendanceRate: attendees.length ? Math.round((attended * 1000) / attendees.length) / 10 : 0,
    },
    attendees, legacyExternalPanel: event.isLegacyArchive, externalScans: [],
    evaluation: {
      responseCount: evaluationRows.length,
      averageExperience: evaluationRows.length ? Math.round((evaluationRows.reduce((s, e) => s + e.overallExperience, 0) / evaluationRows.length) * 10) / 10 : 0,
      averageRecommendation: evaluationRows.length ? Math.round((evaluationRows.reduce((s, e) => s + e.recommendScore, 0) / evaluationRows.length) * 10) / 10 : 0,
      responses: evaluationRows,
    },
  });
});
app.get("/api/Events/:id", requireAuth(), (req, res) => {
  const event = db.events.find((e) => e.eventId === Number(req.params.id));
  if (!event) return fail(res, 404, "Event not found.");
  res.json(staffEventShape(event));
});
function upsertEventFromBody(existing, body, userId) {
  const item = existing || { eventId: next("event"), createdByUserId: userId, createdAt: now() };
  Object.assign(item, {
    eventName: String(body.eventName || "").trim(), description: String(body.description || "").trim(),
    venue: String(body.venue || "").trim(), venueAddress: String(body.venueAddress || "").trim(),
    venueLatitude: body.venueLatitude ?? null, venueLongitude: body.venueLongitude ?? null,
    startDate: body.startDate, endDate: body.endDate, salesOpenAt: body.salesOpenAt || null, salesCloseAt: body.salesCloseAt || null,
    capacity: Number(body.capacity || 0), status: body.status || "draft", currency: String(body.currency || "LSL").toUpperCase(),
    approvalMode: body.approvalMode || "manual", requiredApprovals: Number(body.requiredApprovals || 1),
    reservationMinutes: Number(body.reservationMinutes || 1440), mobileCheckInEnabled: Boolean(body.mobileCheckInEnabled),
    mobileCheckInOpenAt: body.mobileCheckInOpenAt || null, mobileCheckInCloseAt: body.mobileCheckInCloseAt || null,
    checkInRadiusMeters: Number(body.checkInRadiusMeters || 250), selfieRequired: body.selfieRequired !== false,
    locationRequired: body.locationRequired !== false, evaluationEnabled: body.evaluationEnabled !== false,
    evaluationOpenAt: body.evaluationOpenAt || null, evaluationCloseAt: body.evaluationCloseAt || null,
    isLegacyArchive: Boolean(item.isLegacyArchive), contactEmail: String(body.contactEmail || "").trim(),
    contactPhone: String(body.contactPhone || "").trim(), updatedAt: now(),
  });
  if (item.status === "published" && !(body.ticketTypes || []).some((t) => t.isActive !== false)) return "A published event must have at least one ticket type.";
  if (item.status === "published" && !(body.paymentMethods || []).some((m) => m.isActive !== false)) return "A published event must have at least one payment method.";
  if (item.approvalMode === "automatic") return "Automatic-only approval cannot be enabled until a trusted payment provider is configured. Use hybrid or manual approval.";
  if ((item.approvalMode === "manual" || item.approvalMode === "hybrid") && !(body.approvers || []).length && !item.isLegacyArchive) {
    return "Manual and hybrid approval require at least one responsible approver.";
  }
  if (!existing) db.events.push(item);
  const keepTypes = new Set();
  for (const [index, t] of (body.ticketTypes || []).entries()) {
    let row = t.eventTicketTypeId ? db.ticketTypes.find((x) => x.eventTicketTypeId === t.eventTicketTypeId) : null;
    if (!row) { row = { eventTicketTypeId: next("ticketType"), eventId: item.eventId }; db.ticketTypes.push(row); }
    Object.assign(row, { name: t.name, description: t.description || "", benefits: t.benefits || "", price: Number(t.price || 0), capacity: Number(t.capacity || 0), isActive: t.isActive !== false, sortOrder: t.sortOrder ?? index });
    keepTypes.add(row.eventTicketTypeId);
  }
  db.ticketTypes.filter((t) => t.eventId === item.eventId && !keepTypes.has(t.eventTicketTypeId)).forEach((t) => { t.isActive = false; });
  const keepMethods = new Set();
  for (const [index, m] of (body.paymentMethods || []).entries()) {
    let row = m.eventPaymentMethodId ? db.paymentMethods.find((x) => x.eventPaymentMethodId === m.eventPaymentMethodId) : null;
    if (!row) { row = { eventPaymentMethodId: next("paymentMethod"), eventId: item.eventId, isConfigured: false }; db.paymentMethods.push(row); }
    Object.assign(row, { methodType: m.methodType, displayName: m.displayName, instructions: m.instructions || "", accountName: m.accountName || "", accountIdentifier: m.accountIdentifier || "", bankName: m.bankName || "", branchCode: m.branchCode || "", merchantCode: m.merchantCode || "", isAutomated: Boolean(m.isAutomated), isActive: m.isActive !== false, sortOrder: m.sortOrder ?? index });
    keepMethods.add(row.eventPaymentMethodId);
  }
  db.paymentMethods.filter((m) => m.eventId === item.eventId && !keepMethods.has(m.eventPaymentMethodId)).forEach((m) => { m.isActive = false; });
  db.approvers = db.approvers.filter((a) => a.eventId !== item.eventId);
  for (const a of body.approvers || []) {
    db.approvers.push({ eventApproverId: next("approver"), eventId: item.eventId, userId: a.userId || null, approverRole: a.approverRole, approvalLevel: Number(a.approvalLevel || 1), isPrimary: Boolean(a.isPrimary), isActive: a.isActive !== false });
  }
  return item;
}
app.post("/api/Events", requireAuth(["SystemAdmin", "EventsTeam"]), (req, res) => {
  const result = upsertEventFromBody(null, req.body, req.user.userId);
  if (typeof result === "string") return fail(res, 400, result);
  writeAudit(req.user, "event.create", "Event", result.eventId, `Created event ${result.eventName}.`);
  res.status(201).json({ eventId: result.eventId });
});
app.put("/api/Events/:id", requireAuth(["SystemAdmin", "EventsTeam"]), (req, res) => {
  const event = db.events.find((e) => e.eventId === Number(req.params.id));
  if (!event) return fail(res, 404, "Event not found.");
  const result = upsertEventFromBody(event, req.body, req.user.userId);
  if (typeof result === "string") return fail(res, 400, result);
  writeAudit(req.user, "event.update", "Event", event.eventId, `Updated event ${event.eventName}.`);
  res.json({ eventId: event.eventId });
});

// ---------- Ticket requests ----------
app.post("/api/TicketRequests", requireAuth(["Client"]), (req, res) => {
  const event = db.events.find((e) => e.eventId === Number(req.body.eventId));
  if (!event || event.status !== "published") return fail(res, 400, "This event is not currently accepting ticket requests.");
  const t = Date.now();
  if (event.salesOpenAt && new Date(event.salesOpenAt).getTime() > t) return fail(res, 400, "Ticket sales have not opened yet.");
  if (event.salesCloseAt && new Date(event.salesCloseAt).getTime() < t) return fail(res, 400, "Ticket sales have closed.");
  db.requests.filter((r) => r.eventId === event.eventId && r.status === "awaiting_payment" && new Date(r.reservationExpiresAt).getTime() < t)
    .forEach((r) => { r.status = "expired"; });
  let attendee = attendeeByUser(req.user.userId);
  const existing = db.requests.find((r) => r.eventId === event.eventId && r.userId === req.user.userId && ACTIVE_REQUEST.includes(r.status));
  if (existing) return fail(res, 409, "You already have an active ticket request for this event.");
  const ticketType = db.ticketTypes.find((x) => x.eventTicketTypeId === Number(req.body.eventTicketTypeId) && x.eventId === event.eventId && x.isActive);
  if (!ticketType) return fail(res, 400, "The selected ticket type is unavailable.");
  const eventReserved = db.requests.filter((r) => r.eventId === event.eventId && ACTIVE_REQUEST.includes(r.status)).length;
  const typeReserved = db.requests.filter((r) => r.eventTicketTypeId === ticketType.eventTicketTypeId && ACTIVE_REQUEST.includes(r.status)).length;
  if (eventReserved >= event.capacity || (ticketType.capacity > 0 && typeReserved >= ticketType.capacity)) {
    return fail(res, 409, "This ticket type is currently full.");
  }
  let discount = null, discountAmount = 0;
  if (req.body.discountCode) {
    const code = String(req.body.discountCode).trim().toUpperCase();
    discount = db.discounts.find((d) => d.eventId === event.eventId && d.code === code && d.isActive);
    if (!discount) return fail(res, 400, "The discount code is invalid or no longer available.");
    discountAmount = discount.discountType === "percentage"
      ? Math.round(ticketType.price * Math.min(100, Math.max(0, discount.value)) ) / 100
      : Math.min(ticketType.price, Math.max(0, discount.value));
  }
  if (!attendee) {
    const parts = req.user.fullName.split(" ");
    attendee = {
      attendeeId: next("attendee"), userId: req.user.userId, firstName: parts[0] || "", lastName: parts.slice(1).join(" "),
      email: req.user.email, phone: req.user.phone, organization: "", position: "", country: "", attendeeTypeId: 1,
      registrationNumber: `ATT-${new Date().getFullYear()}-${alphabetCode(12)}`, status: "pending", registrationDate: now(),
    };
    db.attendees.push(attendee);
  }
  const amountDue = Math.max(0, ticketType.price - discountAmount);
  const request = {
    ticketRequestId: next("request"), requestNumber: `REQ-${alphabetCode(12)}`, paymentReference: `PAY-${alphabetCode(12)}`,
    eventId: event.eventId, userId: req.user.userId, attendeeId: attendee.attendeeId, eventTicketTypeId: ticketType.eventTicketTypeId,
    discountCodeId: discount?.discountCodeId || null, allocationType: "paid",
    status: amountDue <= 0 ? "pending_approval" : "awaiting_payment",
    listPrice: ticketType.price, discountAmount, creditAmount: 0, taxAmount: 0, customerFeeAmount: 0, amountDue,
    currency: event.currency, allocationReason: "", requestedAt: now(),
    reservationExpiresAt: new Date(Date.now() + event.reservationMinutes * 60000).toISOString(),
    approvedAt: null, approvedByUserId: null, rejectionReason: "", updatedAt: now(), ticketId: null,
  };
  db.requests.push(request);
  writeAudit(req.user, "ticket_request.create", "TicketRequest", request.ticketRequestId, `Requested ${ticketType.name} for ${event.eventName}.`);
  res.json({
    ticketRequestId: request.ticketRequestId, requestNumber: request.requestNumber, paymentReference: request.paymentReference,
    amountDue: request.amountDue, currency: request.currency, reservationExpiresAt: request.reservationExpiresAt,
    paymentMethods: eventMethods(event.eventId).filter((m) => m.isActive),
  });
});
app.get("/api/TicketRequests/mine", requireAuth(["Client"]), (req, res) => {
  const attendee = attendeeByUser(req.user.userId);
  if (!attendee) return res.json([]);
  const rows = db.requests.filter((r) => r.attendeeId === attendee.attendeeId).sort((a, b) => new Date(b.requestedAt) - new Date(a.requestedAt));
  res.json(rows.map((r) => {
    const event = db.events.find((e) => e.eventId === r.eventId);
    const type = db.ticketTypes.find((t) => t.eventTicketTypeId === r.eventTicketTypeId);
    const ticket = db.tickets.find((t) => t.ticketRequestId === r.ticketRequestId);
    return {
      ticketRequestId: r.ticketRequestId, requestNumber: r.requestNumber, paymentReference: r.paymentReference,
      status: r.status, rejectionReason: r.rejectionReason, allocationType: r.allocationType,
      listPrice: r.listPrice, discountAmount: r.discountAmount, creditAmount: r.creditAmount, taxAmount: r.taxAmount,
      customerFeeAmount: r.customerFeeAmount, amountDue: r.amountDue, currency: r.currency,
      requestedAt: r.requestedAt, reservationExpiresAt: r.reservationExpiresAt,
      eventInfo: {
        eventId: event.eventId, eventName: event.eventName, venue: event.venue, venueAddress: event.venueAddress,
        venueLatitude: event.venueLatitude, venueLongitude: event.venueLongitude, startDate: event.startDate, endDate: event.endDate,
        mobileCheckInEnabled: event.mobileCheckInEnabled, mobileCheckInOpenAt: event.mobileCheckInOpenAt, mobileCheckInCloseAt: event.mobileCheckInCloseAt,
        paymentMethods: eventMethods(event.eventId).filter((m) => m.isActive),
      },
      ticketType: { eventTicketTypeId: type.eventTicketTypeId, name: type.name, benefits: type.benefits },
      payments: requestPayments(r.ticketRequestId).map((p) => ({
        paymentId: p.paymentId, amount: p.amount, refundedAmount: p.refundedAmount, chargebackAmount: p.chargebackAmount,
        currency: p.currency, paymentMethod: p.paymentMethod, status: p.status, providerTransactionId: p.providerTransactionId,
        paymentDate: p.paymentDate, approvedAt: p.approvedAt, reviewNotes: p.reviewNotes,
      })),
      ticket: ticket ? { ticketId: ticket.ticketId, ticketNumber: ticket.ticketNumber, status: ticket.status, issuedAt: ticket.issuedAt, checkedInAt: ticket.checkedInAt, qrPayload: signTicket(ticket) } : null,
    };
  }));
});
app.get("/api/TicketRequests/queue", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (_req, res) => {
  res.json(db.requests.slice().sort((a, b) => new Date(b.requestedAt) - new Date(a.requestedAt)).map(queueShape));
});
app.post("/api/TicketRequests/allocate", requireAuth(["SystemAdmin", "EventsTeam", "Finance"]), (req, res) => {
  if (!["complimentary", "sponsor", "partner"].includes(req.body.allocationType)) return fail(res, 400, "Unknown allocation type.");
  if (!String(req.body.reason || "").trim()) return fail(res, 400, "A reason is required for non-paid tickets.");
  const event = db.events.find((e) => e.eventId === Number(req.body.eventId));
  const attendee = db.attendees.find((a) => a.attendeeId === Number(req.body.attendeeId));
  const type = db.ticketTypes.find((t) => t.eventTicketTypeId === Number(req.body.eventTicketTypeId) && t.isActive);
  if (!event || !attendee || !type) return fail(res, 400, "Event, attendee or ticket type was not found.");
  const request = {
    ticketRequestId: next("request"), requestNumber: `REQ-${alphabetCode(12)}`, paymentReference: `NCP-${alphabetCode(12)}`,
    eventId: event.eventId, userId: attendee.userId || req.user.userId, attendeeId: attendee.attendeeId,
    eventTicketTypeId: type.eventTicketTypeId, discountCodeId: null, allocationType: req.body.allocationType,
    status: "pending_approval", listPrice: type.price, discountAmount: type.price, creditAmount: 0, taxAmount: 0,
    customerFeeAmount: 0, amountDue: 0, currency: event.currency, allocationReason: String(req.body.reason).trim(),
    requestedAt: now(), reservationExpiresAt: event.endDate, approvedAt: null, approvedByUserId: null, rejectionReason: "",
    updatedAt: now(), ticketId: null,
  };
  db.requests.push(request);
  writeAudit(req.user, "ticket.allocate_request", "TicketRequest", request.ticketRequestId, `Created a ${request.allocationType} ticket allocation.`);
  res.json({ ticketRequestId: request.ticketRequestId, requestNumber: request.requestNumber, status: request.status });
});
app.post("/api/TicketRequests/:id/approve-allocation", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const request = db.requests.find((r) => r.ticketRequestId === Number(req.params.id));
  if (!request) return fail(res, 404, "Ticket request not found.");
  if (request.allocationType === "paid" && request.amountDue > 0) return fail(res, 400, "Paid requests must be approved through the payment workflow.");
  if (request.ticketId || ["ticket_issued", "checked_in"].includes(request.status)) return fail(res, 409, "A ticket has already been issued for this request.");
  if (!canApproveEvent(req.user, request.eventId)) return fail(res, 403, "Forbidden.");
  const event = db.events.find((e) => e.eventId === request.eventId);
  db.approvals.push({ approvalRecordId: next("approval"), ticketRequestId: request.ticketRequestId, paymentId: null, actorUserId: req.user.userId, decision: "approved", approvalLevel: 1, notes: String(req.body.notes || "").trim(), createdAt: now() });
  const approvalCount = db.approvals.filter((a) => a.ticketRequestId === request.ticketRequestId && a.decision === "approved").length;
  request.status = approvalCount >= event.requiredApprovals ? "approved" : "pending_approval";
  request.updatedAt = now();
  let ticket = null;
  if (approvalCount >= event.requiredApprovals) ticket = issueTicket(request, req.user.userId);
  res.json({ status: request.status, ticketNumber: ticket?.ticketNumber, approvals: approvalCount, required: event.requiredApprovals });
});
app.post("/api/TicketRequests/:id/reject-allocation", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const request = db.requests.find((r) => r.ticketRequestId === Number(req.params.id));
  if (!request) return fail(res, 404, "Ticket request not found.");
  request.status = "rejected";
  request.rejectionReason = String(req.body.reason || "").trim();
  request.updatedAt = now();
  res.json({ status: request.status, rejectionReason: request.rejectionReason });
});

// ---------- Payments ----------
app.post("/api/Payment/submit", requireAuth(["Client"]), upload.single("proof"), (req, res) => {
  const proof = req.file;
  if (!proof) return fail(res, 400, "Payment proof is required.");
  if (!["image/jpeg", "image/png", "application/pdf"].includes((proof.mimetype || "").toLowerCase())) return fail(res, 400, "Payment proof must be a JPG, PNG or PDF file.");
  if (!jpegOrPngOrPdf(proof.buffer, proof.mimetype)) return fail(res, 400, "Payment proof content does not match its file type.");
  const attendee = attendeeByUser(req.user.userId);
  if (!attendee) return fail(res, 400, "Attendee profile not found.");
  const request = db.requests.find((r) => r.ticketRequestId === Number(req.body.ticketRequestId) && r.attendeeId === attendee.attendeeId);
  if (!request) return fail(res, 404, "Ticket request not found.");
  if (!["awaiting_payment", "underpaid", "overpaid_review"].includes(request.status)) return fail(res, 409, `Payment cannot be submitted while the request is '${request.status}'.`);
  if (new Date(request.reservationExpiresAt).getTime() < Date.now()) {
    request.status = "expired";
    return fail(res, 409, "The ticket reservation has expired. Request the ticket again.");
  }
  const method = db.paymentMethods.find((m) => m.eventPaymentMethodId === Number(req.body.eventPaymentMethodId) && m.isActive);
  if (!method) return fail(res, 400, "The selected payment method is unavailable.");
  const providerReference = String(req.body.transactionReference || "").trim();
  if (!providerReference) return fail(res, 400, "The payment transaction reference is required.");
  if (db.payments.some((p) => p.providerTransactionId === providerReference)) return fail(res, 409, "This transaction reference has already been submitted.");
  const amount = Number(req.body.amount);
  if (!(amount > 0)) return fail(res, 400, "The paid amount must be greater than zero.");
  const previously = submittedTotal(request.ticketRequestId);
  const total = previously + amount;
  const amountStatus = total < request.amountDue ? "underpaid" : total > request.amountDue ? "overpaid_review" : "submitted";
  const requestStatus = amountStatus === "underpaid" ? "underpaid" : amountStatus === "overpaid_review" ? "overpaid_review" : "pending_approval";
  const payment = {
    paymentId: next("payment"), attendeeId: attendee.attendeeId, ticketRequestId: request.ticketRequestId,
    eventPaymentMethodId: method.eventPaymentMethodId, amount, amountDue: request.amountDue, processingFee: 0,
    refundedAmount: 0, chargebackAmount: 0, netSettledAmount: amount, currency: request.currency, paymentMethod: method.methodType,
    transactionRef: `SYS-${crypto.randomBytes(8).toString("hex")}`, providerTransactionId: providerReference,
    status: amountStatus, paymentDate: now(), paidAt: req.body.paidAt || now(), verifiedAt: null, verifiedByUserId: null,
    approvedAt: null, approvedByUserId: null, isAutomatedVerification: false,
    payerName: String(req.body.payerName || "").trim(), payerPhone: String(req.body.payerPhone || "").trim(),
    reviewNotes: "", updatedAt: now(),
  };
  db.payments.push(payment);
  db.proofs.push({
    paymentProofId: next("proof"), paymentId: payment.paymentId, fileName: path.basename(proof.originalname || "proof.bin"),
    contentType: proof.mimetype.toLowerCase(), fileData: proof.buffer, sha256: crypto.createHash("sha256").update(proof.buffer).digest("hex"),
    isProviderGenerated: false, uploadedAt: now(), uploadedByUserId: req.user.userId,
  });
  request.status = requestStatus;
  request.updatedAt = now();
  writeAudit(req.user, "payment.submit", "Payment", payment.paymentId, `Submitted payment evidence for request ${request.requestNumber}.`);
  res.json({
    paymentId: payment.paymentId, status: payment.status, requestStatus, submittedTotal: total, amountDue: request.amountDue,
    message: amountStatus === "underpaid" ? "Payment recorded as underpaid and cannot be approved yet."
      : amountStatus === "overpaid_review" ? "Payment recorded and flagged for overpayment review."
        : "Payment evidence submitted to the assigned approver.",
  });
});
app.get("/api/Payment", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const eventId = req.query.eventId ? Number(req.query.eventId) : null;
  const rows = db.payments.filter((p) => {
    if (!eventId) return true;
    const r = db.requests.find((x) => x.ticketRequestId === p.ticketRequestId);
    return r?.eventId === eventId;
  }).sort((a, b) => new Date(b.paymentDate) - new Date(a.paymentDate));
  res.json(rows.map((p) => {
    const request = db.requests.find((r) => r.ticketRequestId === p.ticketRequestId);
    const event = request ? db.events.find((e) => e.eventId === request.eventId) : null;
    const attendee = db.attendees.find((a) => a.attendeeId === p.attendeeId);
    const type = request ? db.ticketTypes.find((t) => t.eventTicketTypeId === request.eventTicketTypeId) : null;
    const proofs = db.proofs.filter((x) => x.paymentId === p.paymentId);
    return {
      paymentId: p.paymentId, amount: p.amount, amountDue: p.amountDue, processingFee: p.processingFee, refundedAmount: p.refundedAmount,
      chargebackAmount: p.chargebackAmount, netSettledAmount: p.netSettledAmount, currency: p.currency, paymentMethod: p.paymentMethod,
      providerTransactionId: p.providerTransactionId, status: p.status, paymentDate: p.paymentDate, paidAt: p.paidAt,
      verifiedAt: p.verifiedAt, verifiedByUserId: p.verifiedByUserId, approvedAt: p.approvedAt, approvedByUserId: p.approvedByUserId,
      isAutomatedVerification: p.isAutomatedVerification, payerName: p.payerName, payerPhone: p.payerPhone, reviewNotes: p.reviewNotes,
      proofCount: proofs.length,
      proofs: proofs.map((proof) => ({ paymentProofId: proof.paymentProofId, fileName: proof.fileName, contentType: proof.contentType, sha256: proof.sha256, isProviderGenerated: proof.isProviderGenerated, uploadedAt: proof.uploadedAt })),
      request: request ? {
        ticketRequestId: request.ticketRequestId, requestNumber: request.requestNumber, paymentReference: request.paymentReference,
        status: request.status, eventId: request.eventId, eventName: event?.eventName,
        approvalCount: db.approvals.filter((a) => a.ticketRequestId === request.ticketRequestId && a.decision === "approved").length,
        requiredApprovals: event?.requiredApprovals, ticketType: type?.name,
        attendeeName: `${attendee?.firstName || ""} ${attendee?.lastName || ""}`.trim(), email: attendee?.email, phone: attendee?.phone,
      } : null,
    };
  }));
});
app.get("/api/Payment/:paymentId/proof/:proofId", requireAuth(), (req, res) => {
  const proof = db.proofs.find((p) => p.paymentProofId === Number(req.params.proofId) && p.paymentId === Number(req.params.paymentId));
  if (!proof) return res.status(404).end();
  res.setHeader("Content-Type", proof.contentType);
  res.setHeader("Content-Disposition", `inline; filename="${proof.fileName}"`);
  res.send(proof.fileData);
});
app.post("/api/Payment/:id/approve", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const payment = db.payments.find((p) => p.paymentId === Number(req.params.id));
  if (!payment) return fail(res, 404, "Payment request not found.");
  if (payment.status === "approved") return fail(res, 409, "This payment is already approved.");
  const request = db.requests.find((r) => r.ticketRequestId === payment.ticketRequestId);
  if (!request) return fail(res, 404, "Payment request not found.");
  if (request.ticketId) return fail(res, 409, "A ticket has already been issued for this request.");
  const total = submittedTotal(request.ticketRequestId);
  if (total < request.amountDue) return fail(res, 400, "The combined submitted payments do not yet cover the ticket price.", { submittedTotal: total, amountDue: request.amountDue });
  if (total > request.amountDue && !String(req.body.notes || "").trim()) return fail(res, 400, "Overpayment approval requires review notes.");
  if (!canApproveEvent(req.user, request.eventId)) return fail(res, 403, "Forbidden.");
  const event = db.events.find((e) => e.eventId === request.eventId);
  db.approvals.push({ approvalRecordId: next("approval"), ticketRequestId: request.ticketRequestId, paymentId: payment.paymentId, actorUserId: req.user.userId, decision: "approved", approvalLevel: 1, notes: String(req.body.notes || "").trim(), createdAt: now() });
  const approvalCount = db.approvals.filter((a) => a.ticketRequestId === request.ticketRequestId && a.decision === "approved").length;
  request.status = approvalCount >= event.requiredApprovals ? "approved" : "pending_approval";
  let ticket = null;
  if (approvalCount >= event.requiredApprovals) {
    requestPayments(request.ticketRequestId).filter((p) => COUNTS_PAYMENT.includes(p.status)).forEach((p) => {
      p.status = "approved"; p.approvedAt = now(); p.approvedByUserId = req.user.userId; p.reviewNotes = String(req.body.notes || "").trim(); p.updatedAt = now();
    });
    ticket = issueTicket(request, req.user.userId);
  }
  writeAudit(req.user, "payment.approve", "Payment", payment.paymentId, `Approved payment for request ${request.requestNumber}.`);
  res.json({ paymentStatus: payment.status, requestStatus: request.status, approvalCount, requiredApprovals: event.requiredApprovals, ticketNumber: ticket?.ticketNumber });
});
app.post("/api/Payment/:id/reject", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const payment = db.payments.find((p) => p.paymentId === Number(req.params.id));
  if (!payment) return fail(res, 404, "Payment not found.");
  const request = db.requests.find((r) => r.ticketRequestId === payment.ticketRequestId);
  payment.status = "rejected";
  payment.reviewNotes = String(req.body.reason || "").trim();
  payment.updatedAt = now();
  if (request) { request.status = "rejected"; request.rejectionReason = payment.reviewNotes; request.updatedAt = now(); }
  res.json({ status: payment.status, requestStatus: request?.status });
});
app.post("/api/Payment/:id/adjustment", requireAuth(["SystemAdmin", "Finance"]), (req, res) => {
  const payment = db.payments.find((p) => p.paymentId === Number(req.params.id));
  if (!payment) return fail(res, 404, "Payment not found.");
  const amount = Number(req.body.amount);
  if (req.body.type === "refund") {
    payment.refundedAmount += amount;
    if (payment.refundedAmount >= payment.amount) payment.status = "refunded";
  } else {
    payment.chargebackAmount += amount;
    payment.status = "chargeback";
  }
  payment.netSettledAmount = payment.amount - payment.processingFee - payment.refundedAmount - payment.chargebackAmount;
  payment.updatedAt = now();
  res.json({ status: payment.status, refundedAmount: payment.refundedAmount, chargebackAmount: payment.chargebackAmount, netSettledAmount: payment.netSettledAmount });
});

// ---------- Tickets ----------
function ticketResponse(ticket) {
  const request = db.requests.find((r) => r.ticketRequestId === ticket.ticketRequestId);
  const event = db.events.find((e) => e.eventId === request.eventId);
  const attendee = db.attendees.find((a) => a.attendeeId === request.attendeeId);
  const type = db.ticketTypes.find((t) => t.eventTicketTypeId === request.eventTicketTypeId);
  return {
    ticketId: ticket.ticketId, ticketNumber: ticket.ticketNumber, status: ticket.status, issuedAt: ticket.issuedAt,
    checkedInAt: ticket.checkedInAt, sentEmailAt: ticket.sentEmailAt, sentWhatsAppAt: ticket.sentWhatsAppAt, printCount: ticket.printCount,
    qrPayload: signTicket(ticket),
    attendee: { firstName: attendee?.firstName, lastName: attendee?.lastName, email: attendee?.email, phone: attendee?.phone, organization: attendee?.organization },
    eventInfo: {
      eventId: event.eventId, eventName: event.eventName, venue: event.venue, venueAddress: event.venueAddress,
      venueLatitude: event.venueLatitude, venueLongitude: event.venueLongitude, startDate: event.startDate, endDate: event.endDate,
      mobileCheckInEnabled: event.mobileCheckInEnabled, mobileCheckInOpenAt: event.mobileCheckInOpenAt, mobileCheckInCloseAt: event.mobileCheckInCloseAt,
    },
    ticketType: { name: type?.name, benefits: type?.benefits },
    allocationType: request.allocationType, amountDue: request.amountDue, currency: request.currency,
  };
}
app.get("/api/Tickets/:ticketNumber/qr", requireAuth(), async (req, res) => {
  const ticket = db.tickets.find((t) => t.ticketNumber === req.params.ticketNumber);
  if (!ticket) return res.status(404).end();
  const png = await QRCode.toBuffer(signTicket(ticket), { margin: 1, width: 360 });
  res.type("png").send(png);
});
app.get("/api/Tickets/:ticketNumber", requireAuth(), (req, res) => {
  const ticket = db.tickets.find((t) => t.ticketNumber === req.params.ticketNumber);
  if (!ticket) return fail(res, 404, "Ticket not found.");
  res.json(ticketResponse(ticket));
});
app.post("/api/Tickets/:ticketNumber/printed", requireAuth(), (req, res) => {
  const ticket = db.tickets.find((t) => t.ticketNumber === req.params.ticketNumber);
  if (!ticket) return fail(res, 404, "Ticket not found.");
  ticket.printCount += 1;
  res.json({ printCount: ticket.printCount });
});
app.post("/api/Tickets/:ticketNumber/void", requireAuth(["SystemAdmin", "EventsTeam"]), (req, res) => {
  const ticket = db.tickets.find((t) => t.ticketNumber === req.params.ticketNumber);
  if (!ticket) return fail(res, 404, "Ticket not found.");
  if (ticket.status === "checked_in") return fail(res, 400, "A checked-in ticket cannot be voided.");
  ticket.status = "void"; ticket.voidedAt = now(); ticket.voidReason = String(req.body.reason || "").trim();
  res.json({ status: ticket.status });
});

// ---------- Check-in ----------
function completeCheckin(ticket, method, extras = {}) {
  if (ticket.status === "checked_in") {
    const request = db.requests.find((r) => r.ticketRequestId === ticket.ticketRequestId);
    const event = db.events.find((e) => e.eventId === request.eventId);
    const type = db.ticketTypes.find((t) => t.eventTicketTypeId === request.eventTicketTypeId);
    const user = db.users.find((u) => u.userId === request.userId);
    return { success: false, isDuplicate: true, message: `This ticket was already checked in at ${ticket.checkedInAt} UTC.`, ticketNumber: ticket.ticketNumber, attendeeName: user?.fullName, eventName: event.eventName, ticketType: type?.name, checkedInAt: ticket.checkedInAt };
  }
  if (ticket.status !== "issued") return { success: false, isDuplicate: false, message: `Ticket cannot be checked in because its status is '${ticket.status}'.` };
  const request = db.requests.find((r) => r.ticketRequestId === ticket.ticketRequestId);
  const event = db.events.find((e) => e.eventId === request.eventId);
  const type = db.ticketTypes.find((t) => t.eventTicketTypeId === request.eventTicketTypeId);
  const attendee = db.attendees.find((a) => a.attendeeId === request.attendeeId);
  ticket.status = "checked_in";
  ticket.checkedInAt = now();
  request.status = "checked_in";
  if (attendee) { attendee.status = "checked_in"; attendee.checkInTime = ticket.checkedInAt; }
  const log = {
    logId: next("checkin"), attendeeId: attendee?.attendeeId || 0, ticketId: ticket.ticketId, eventId: event.eventId,
    checkInTime: ticket.checkedInAt, method, deviceInfo: extras.deviceInfo || "", checkedInByUserId: extras.staffUserId || null,
    ipAddress: "", latitude: extras.latitude ?? null, longitude: extras.longitude ?? null,
    locationAccuracyMeters: extras.accuracy ?? null, withinGeofence: extras.withinGeofence ?? null,
    selfieData: extras.selfie || null, selfieContentType: extras.selfieContentType || null, selfieSha256: extras.selfieHash || null,
  };
  db.checkins.unshift(log);
  return {
    success: true, isDuplicate: false, message: "Check-in completed successfully.", ticketNumber: ticket.ticketNumber,
    attendeeName: attendee ? `${attendee.firstName} ${attendee.lastName}`.trim() : db.users.find((u) => u.userId === request.userId)?.fullName,
    eventName: event.eventName, ticketType: type?.name, method, checkedInAt: ticket.checkedInAt,
    distanceFromVenueMeters: extras.distance ?? null,
  };
}
app.post("/api/Checkin/scan", requireAuth(["SystemAdmin", "EventsTeam", "CheckInStaff"]), (req, res) => {
  const value = (req.body.qrData || req.body.ticketId || "").trim();
  if (!value) return fail(res, 400, "Ticket QR data is required.");
  const number = validateTicketPayload(value) || value;
  const ticket = db.tickets.find((t) => t.ticketNumber === number);
  if (!ticket) return fail(res, 400, "Ticket not found or QR code is invalid.");
  const result = completeCheckin(ticket, "staff_scan", { staffUserId: req.user.userId, deviceInfo: req.body.deviceInfo });
  if (result.isDuplicate) return res.status(409).json(result);
  if (!result.success) return res.status(400).json(result);
  res.json(result);
});
app.post("/api/Checkin/mobile", requireAuth(["Client"]), upload.single("selfie"), (req, res) => {
  const selfie = req.file;
  if (!selfie) return fail(res, 400, "A live selfie is required.");
  const ticketNumber = validateTicketPayload(req.body.qrPayload);
  if (!ticketNumber) return fail(res, 400, "Ticket QR code is invalid.");
  const ticket = db.tickets.find((t) => t.ticketNumber === ticketNumber);
  if (!ticket) return fail(res, 400, "Ticket not found.");
  const request = db.requests.find((r) => r.ticketRequestId === ticket.ticketRequestId);
  if (request.userId !== req.user.userId) return fail(res, 400, "This ticket does not belong to the signed-in attendee.");
  const event = db.events.find((e) => e.eventId === request.eventId);
  const t = Date.now();
  if (!event.mobileCheckInEnabled) return fail(res, 400, "Mobile/walk-in check-in is not enabled for this event.");
  if (!event.mobileCheckInOpenAt || t < new Date(event.mobileCheckInOpenAt).getTime() || t > new Date(event.mobileCheckInCloseAt).getTime()) {
    return fail(res, 400, "Mobile/walk-in check-in is outside the authorized period.");
  }
  const lat = Number(req.body.latitude), lon = Number(req.body.longitude), acc = Number(req.body.accuracyMeters);
  if (!(acc > 0) || acc > 500) return fail(res, 400, "Location accuracy is too low. Enable precise location and try again.");
  const distance = distanceMeters(lat, lon, event.venueLatitude, event.venueLongitude);
  const allowed = event.checkInRadiusMeters + Math.min(acc, 50);
  if (distance > allowed) return fail(res, 400, `You are approximately ${Math.round(distance)} metres from the venue and outside the authorized check-in area.`);
  const result = completeCheckin(ticket, req.body.method || "mobile_self_checkin", {
    deviceInfo: req.body.deviceInfo, latitude: lat, longitude: lon, accuracy: acc, withinGeofence: true,
    selfie: selfie.buffer, selfieContentType: selfie.mimetype, selfieHash: crypto.createHash("sha256").update(selfie.buffer).digest("hex"),
    distance: Math.round(distance * 100) / 100,
  });
  if (result.isDuplicate) return res.status(409).json(result);
  if (!result.success) return res.status(400).json(result);
  res.json(result);
});
app.get("/api/Checkin/logs", requireAuth(["SystemAdmin", "EventsTeam", "CheckInStaff", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (_req, res) => {
  res.json(db.checkins.map((c) => {
    const attendee = db.attendees.find((a) => a.attendeeId === c.attendeeId);
    const event = db.events.find((e) => e.eventId === c.eventId);
    const ticket = db.tickets.find((t) => t.ticketId === c.ticketId);
    return {
      logId: c.logId, attendeeId: c.attendeeId, ticketId: c.ticketId, eventId: c.eventId,
      ticketNumber: ticket?.ticketNumber || "", attendeeName: attendee ? `${attendee.firstName} ${attendee.lastName}`.trim() : "",
      eventName: event?.eventName || "", checkInTime: c.checkInTime, method: c.method, deviceInfo: c.deviceInfo,
      latitude: c.latitude, longitude: c.longitude, locationAccuracyMeters: c.locationAccuracyMeters,
      withinGeofence: c.withinGeofence, hasSelfie: Boolean(c.selfieData && c.selfieData.length), checkedInByUserId: c.checkedInByUserId,
    };
  }));
});
app.get("/api/Checkin/logs/:id/selfie", requireAuth(["SystemAdmin", "EventsTeam", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const log = db.checkins.find((c) => c.logId === Number(req.params.id));
  if (!log?.selfieData) return fail(res, 404, "No selfie evidence is stored for this check-in.");
  res.type(log.selfieContentType || "image/jpeg").send(log.selfieData);
});

// ---------- Evaluations / reports / attendees / users ----------
app.get("/api/Evaluation/mine", requireAuth(["Client"]), (req, res) => {
  const attendee = attendeeByUser(req.user.userId);
  if (!attendee) return fail(res, 404, "Attendee profile not found.");
  const t = Date.now();
  const items = db.requests.filter((r) => r.attendeeId === attendee.attendeeId && r.status === "checked_in").map((r) => {
    const event = db.events.find((e) => e.eventId === r.eventId);
    const type = db.ticketTypes.find((x) => x.eventTicketTypeId === r.eventTicketTypeId);
    return {
      eventId: event.eventId, eventName: event.eventName, startDate: event.startDate, endDate: event.endDate, venue: event.venue,
      ticketTypeNameSnapshot: type?.name, evaluationOpenAt: event.evaluationOpenAt, evaluationCloseAt: event.evaluationCloseAt,
      submitted: db.evaluations.some((e) => e.eventId === event.eventId && e.attendeeId === attendee.attendeeId),
      isOpen: event.evaluationEnabled && (!event.evaluationOpenAt || new Date(event.evaluationOpenAt).getTime() <= t) && (!event.evaluationCloseAt || new Date(event.evaluationCloseAt).getTime() >= t),
    };
  });
  res.json(items);
});
app.post("/api/Evaluation/submit", requireAuth(["Client"]), (req, res) => {
  const attendee = attendeeByUser(req.user.userId);
  if (!attendee) return fail(res, 404, "Attendee profile not found.");
  const dto = req.body || {};
  const request = db.requests.find((r) => r.eventId === Number(dto.eventId) && r.attendeeId === attendee.attendeeId && r.status === "checked_in");
  if (!request) return fail(res, 403, "Forbidden.");
  if (db.evaluations.some((e) => e.eventId === Number(dto.eventId) && e.attendeeId === attendee.attendeeId)) {
    return fail(res, 409, "You have already submitted this event evaluation.");
  }
  const evaluation = { evaluationId: next("evaluation"), ...dto, attendeeId: attendee.attendeeId, name: `${attendee.firstName} ${attendee.lastName}`.trim(), organisation: attendee.organization, email: attendee.email, phoneNumber: attendee.phone, submittedAt: now() };
  db.evaluations.push(evaluation);
  res.json({ message: "Thank you. Your evaluation was submitted securely.", evaluationId: evaluation.evaluationId });
});
app.get("/api/Evaluation", requireAuth(["SystemAdmin", "EventsTeam", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const eventId = req.query.eventId ? Number(req.query.eventId) : null;
  res.json(db.evaluations.filter((e) => !eventId || e.eventId === eventId));
});

function buildRevenue(eventId) {
  const requests = db.requests.filter((r) => (!eventId || r.eventId === eventId) && ["approved", "ticket_issued", "checked_in", "refunded"].includes(r.status));
  const payments = db.payments.filter((p) => {
    const r = db.requests.find((x) => x.ticketRequestId === p.ticketRequestId);
    return (!eventId || r?.eventId === eventId) && ["approved", "refunded", "chargeback"].includes(p.status);
  });
  const outstanding = db.requests.filter((r) => (!eventId || r.eventId === eventId) && r.allocationType === "paid" && !["cancelled", "expired", "rejected", "refunded", "checked_in", "ticket_issued"].includes(r.status));
  const currencies = [...new Set([...requests, ...payments, ...outstanding].map((x) => x.currency).filter(Boolean))];
  return currencies.map((currency) => {
    const rr = requests.filter((r) => r.currency === currency);
    const pp = payments.filter((p) => p.currency === currency);
    return {
      currency, ticketListValue: rr.reduce((s, r) => s + r.listPrice, 0),
      discounts: rr.filter((r) => r.allocationType === "paid").reduce((s, r) => s + r.discountAmount, 0),
      creditsRedeemed: rr.reduce((s, r) => s + r.creditAmount, 0),
      complimentaryFaceValue: rr.filter((r) => r.allocationType === "complimentary").reduce((s, r) => s + r.listPrice, 0),
      sponsorTicketFaceValue: rr.filter((r) => r.allocationType === "sponsor").reduce((s, r) => s + r.listPrice, 0),
      partnerTicketFaceValue: rr.filter((r) => r.allocationType === "partner").reduce((s, r) => s + r.listPrice, 0),
      netTicketSales: rr.filter((r) => r.allocationType === "paid").reduce((s, r) => s + r.amountDue, 0),
      cashCollected: pp.reduce((s, p) => s + p.amount, 0), processingFees: pp.reduce((s, p) => s + p.processingFee, 0),
      refunds: pp.reduce((s, p) => s + p.refundedAmount, 0), chargebacks: pp.reduce((s, p) => s + p.chargebackAmount, 0),
      netSettled: pp.reduce((s, p) => s + p.netSettledAmount, 0), taxCollected: rr.reduce((s, r) => s + r.taxAmount, 0),
      customerFees: rr.reduce((s, r) => s + r.customerFeeAmount, 0),
      outstanding: outstanding.filter((r) => r.currency === currency).reduce((s, r) => s + Math.max(0, r.amountDue - submittedTotal(r.ticketRequestId)), 0),
      sponsorCash: 0, partnerCash: 0, inKindValue: 0,
    };
  });
}
app.get("/api/Reports/dashboard", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const eventId = req.query.eventId ? Number(req.query.eventId) : null;
  const issued = db.tickets.filter((t) => {
    const r = db.requests.find((x) => x.ticketRequestId === t.ticketRequestId);
    return !eventId || r?.eventId === eventId;
  });
  const checkedIn = issued.filter((t) => t.status === "checked_in").length;
  const revenue = buildRevenue(eventId);
  const pending = db.requests.filter((r) => (!eventId || r.eventId === eventId) && ["pending_approval", "payment_submitted", "overpaid_review"].includes(r.status)).length;
  const attendees = new Set(db.requests.filter((r) => r.ticketId && (!eventId || r.eventId === eventId)).map((r) => r.attendeeId)).size;
  res.json({
    totalReg: issued.length, totalRequests: db.requests.filter((r) => !eventId || r.eventId === eventId).length,
    attendees, issuedTickets: issued.length, totalCheckedIn: checkedIn, checkedIn,
    pendingApprovals: pending, attendanceRate: issued.length ? Math.round((checkedIn * 1000) / issued.length) / 10 : 0,
    revenue: revenue.length === 1 ? revenue[0].netSettled : 0, revenueCurrency: revenue.length === 1 ? revenue[0].currency : null,
    revenueByCurrency: revenue,
  });
});
app.get("/api/Reports/revenue", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const eventId = req.query.eventId ? Number(req.query.eventId) : null;
  const currencies = buildRevenue(eventId);
  res.json({ generatedAt: now(), eventId, currencies, note: "Revenue is based on approved payment and allocation records, not registration list prices." });
});
app.get("/api/Reports/registrations", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (_req, res) => res.json(db.attendees));
app.get("/api/Reports/attendance", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (_req, res) => res.json(db.attendees.filter((a) => a.status === "checked_in")));

app.get("/api/Attendees", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const canSeeContacts = ["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor"].includes(req.user.role);
  const byAttendee = new Map();
  for (const r of db.requests.filter((x) => x.ticketId)) {
    const a = db.attendees.find((x) => x.attendeeId === r.attendeeId);
    if (!a) continue;
    const event = db.events.find((e) => e.eventId === r.eventId);
    const type = db.ticketTypes.find((t) => t.eventTicketTypeId === r.eventTicketTypeId);
    const ticket = db.tickets.find((t) => t.ticketId === r.ticketId);
    const evaluated = db.evaluations.some((e) => e.eventId === r.eventId && e.attendeeId === a.attendeeId);
    const status = ticket?.status === "checked_in" ? "attended" : "approved";
    const history = { eventId: event.eventId, eventName: event.eventName, eventStartDate: event.startDate, venue: event.venue, ticketType: type?.name || "", status, registeredAt: r.requestedAt, checkedInAt: ticket?.checkedInAt, evaluationSubmitted: evaluated };
    if (!byAttendee.has(a.attendeeId)) byAttendee.set(a.attendeeId, { attendee: a, events: [] });
    byAttendee.get(a.attendeeId).events.push(history);
  }
  const items = [...byAttendee.values()].map(({ attendee: a, events }) => {
    const points = events.reduce((sum, h) => sum + (h.status === "attended" ? 2 : 1) + (h.ticketType.toUpperCase() === "VVIP" ? 2 : h.ticketType.toUpperCase() === "VIP" ? 1 : 0) + (h.evaluationSubmitted ? 1 : 0), 0);
    return {
      attendeeId: a.attendeeId, firstName: a.firstName, lastName: a.lastName,
      email: canSeeContacts ? a.email : null, phone: canSeeContacts ? a.phone : null,
      organization: a.organization, position: a.position, country: a.country, registrationNumber: a.registrationNumber,
      loyaltyPoints: points, loyaltyTier: points >= 7 ? "Platinum" : points >= 4 ? "Golden" : points >= 2 ? "Regular" : "Basic",
      eventCount: events.length, attendedEventCount: events.filter((e) => e.status === "attended").length,
      evaluationsCompleted: events.filter((e) => e.evaluationSubmitted).length, events,
    };
  });
  res.json(items);
});
app.get("/api/Attendees/registered-profiles", requireAuth(["SystemAdmin", "EventsTeam", "Finance"]), (_req, res) => {
  res.json(db.attendees.filter((a) => a.userId).map((a) => ({
    attendeeId: a.attendeeId, firstName: a.firstName, lastName: a.lastName, email: a.email, phone: a.phone,
    organization: a.organization, position: a.position, country: a.country, registrationNumber: a.registrationNumber,
    approvedEvents: db.requests.filter((r) => r.attendeeId === a.attendeeId && r.ticketId).length,
  })));
});

app.get("/api/Users", requireAuth(["SystemAdmin"]), (_req, res) => {
  res.json({
    roles: STAFF,
    users: db.users.map((u) => ({ userId: u.userId, fullName: u.fullName, username: u.username, email: u.email, phone: u.phone, role: u.role, isActive: u.isActive, createdAt: u.createdAt, lastLoginAt: u.lastLoginAt })),
  });
});
app.post("/api/Users", requireAuth(["SystemAdmin"]), (req, res) => {
  if (!STAFF.includes(req.body.role)) return fail(res, 400, "Unknown staff role.");
  const email = String(req.body.email || "").trim().toLowerCase();
  const username = String(req.body.username || "").trim();
  if (db.users.some((u) => u.email === email || u.username === username)) return fail(res, 409, "Username or email is already in use.");
  const user = {
    userId: next("user"), fullName: String(req.body.fullName || "").trim(), username, email,
    phone: String(req.body.phone || "").trim(), passwordHash: hashPassword(req.body.password),
    role: req.body.role, isActive: true, createdAt: now(), lastLoginAt: null,
  };
  db.users.push(user);
  res.json({ userId: user.userId, fullName: user.fullName, username: user.username, email: user.email, phone: user.phone, role: user.role, isActive: user.isActive });
});
app.put("/api/Users/:id", requireAuth(["SystemAdmin"]), (req, res) => {
  const user = db.users.find((u) => u.userId === Number(req.params.id));
  if (!user) return fail(res, 404, "User not found.");
  user.fullName = String(req.body.fullName || "").trim();
  user.phone = String(req.body.phone || "").trim();
  user.role = req.body.role;
  user.isActive = Boolean(req.body.isActive);
  res.json({ userId: user.userId, fullName: user.fullName, username: user.username, email: user.email, phone: user.phone, role: user.role, isActive: user.isActive });
});

app.get("/api/Notifications", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor"]), (req, res) => {
  const status = req.query.status;
  res.json(db.notifications.filter((n) => !status || n.status === status).map((n) => ({
    ...n,
    ticketNumber: db.tickets.find((t) => t.ticketId === n.ticketId)?.ticketNumber || null,
    requestNumber: db.requests.find((r) => r.ticketRequestId === n.ticketRequestId)?.requestNumber || null,
  })));
});
app.get("/api/Audit", requireAuth(["SystemAdmin", "InternalAuditor", "GeneralManager", "ManagingDirector", "Finance"]), (req, res) => {
  const page = Math.max(1, Number(req.query.page || 1));
  const pageSize = Math.min(200, Math.max(1, Number(req.query.pageSize || 50)));
  let items = db.audits;
  if (req.query.action) items = items.filter((a) => a.action.includes(req.query.action));
  if (req.query.entityType) items = items.filter((a) => a.entityType === req.query.entityType);
  res.json({ total: items.length, page, pageSize, items: items.slice((page - 1) * pageSize, page * pageSize) });
});

app.post("/api/Support/ask", requireAuth(), async (req, res) => {
  const profile = publicProfile();
  const question = String(req.body.question || "").trim();
  const q = question.toLowerCase();
  const sources = [];
  const notes = [];
  const placeMatch = question.match(/\b(?:in|at|for|near)\s+([A-Z][A-Za-z]+(?:\s+[A-Z][A-Za-z]+)?)/i);
  const place = placeMatch ? placeMatch[1] : (q.includes("johannesburg") ? "Johannesburg" : "Maseru");
  async function json(url) {
    const response = await fetch(url, { headers: { "User-Agent": "SceneryEventsConcierge/1.0", Accept: "application/json" } });
    if (!response.ok) throw new Error(String(response.status));
    return response.json();
  }
  try {
    if (/weather|wear|rain|cold|hot|forecast|jacket|pack/.test(q)) {
      const geo = await json(`https://geocoding-api.open-meteo.com/v1/search?name=${encodeURIComponent(place)}&count=1&format=json`);
      const hit = geo.results && geo.results[0];
      const lat = hit ? hit.latitude : -29.31;
      const lon = hit ? hit.longitude : 27.48;
      const label = hit ? `${hit.name}, ${hit.country}` : place;
      const wx = await json(`https://api.open-meteo.com/v1/forecast?latitude=${lat}&longitude=${lon}&current=temperature_2m,apparent_temperature,weather_code,wind_speed_10m&daily=temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=Africa%2FMaseru&forecast_days=2`);
      const t = wx.current.temperature_2m;
      const min = wx.daily.temperature_2m_min[0];
      const max = wx.daily.temperature_2m_max[0];
      const rain = wx.daily.precipitation_probability_max[0];
      notes.push(`Live weather for ${label}: ${t}°C (feels ${wx.current.apparent_temperature}°C), today ${min}–${max}°C, rain chance ${rain}%.`);
      notes.push(t < 12 || min < 8 ? "Wear a warm jacket, closed shoes and a layer for evening." : rain >= 40 ? "Carry a rain shell and a light layer." : "Breathable day clothes plus one layer after sunset. Highland UV is strong.");
      sources.push("Open-Meteo");
    }
  } catch { notes.push("Live weather was unavailable just now. In Maseru pack a layer — nights are often cold at altitude."); }
  try {
    if (/currency|loti|rand|exchange|usd|forex|convert/.test(q)) {
      const fx = await json("https://api.frankfurter.app/latest?from=USD&to=ZAR");
      notes.push(`Live FX: 1 USD = ${fx.rates.ZAR} ZAR. The loti is pegged 1:1 with the rand.`);
      sources.push("Frankfurter / ECB");
    }
  } catch { /* optional */ }
  try {
    if (/lesotho|maseru|visa|border|airport|history|what is|who is|news|current/.test(q)) {
      const topic = /visa|border|airport|lesotho|maseru/.test(q) ? "Lesotho" : question.replace(/^(what is|who is|tell me about)\s+/i, "");
      const wiki = await json(`https://en.wikipedia.org/api/rest_v1/page/summary/${encodeURIComponent(topic.replace(/\s+/g, "_"))}`);
      if (wiki.extract) {
        notes.push(wiki.extract.slice(0, 600));
        sources.push("Wikipedia");
      }
    }
  } catch { /* optional */ }

  if (/pay|mpesa|bank|proof/.test(q)) notes.push("Open My tickets, select Pay, use the exact payment reference, and upload proof. Finance approves before a ticket is issued.");
  else if (/ticket|qr/.test(q)) notes.push("A QR ticket appears only after approval. Open My tickets to display or print it.");
  else if (/check|selfie|scan/.test(q)) notes.push("Staff scan the approved QR. Mobile check-in needs a live selfie and precise location in the authorised window.");
  else if (/login|password|role|access|permission/.test(q)) notes.push(`You are signed in as ${req.user.role}. The portal shows only modules for that role.`);
  if (notes.length === 0) {
    notes.push("I can help with weather and clothing, travel into Lesotho, currency, local orientation, tourism, tickets, payments, check-in and access.");
  }
  const system = /login|password|bug|permission|configuration|dotnet|xampp/.test(q);
  res.json({
    answer: notes.join(" "),
    mode: sources.length ? "live" : "guided",
    sources,
    escalationLabel: system ? "System support" : "Event enquiries",
    escalationPhone: system ? profile.systemSupportPhone : profile.eventEnquiriesPhone,
    escalationEmail: system ? profile.systemSupportEmail : profile.eventEnquiriesEmail,
    systemSupportPhone: profile.systemSupportPhone, systemSupportEmail: profile.systemSupportEmail,
    eventEnquiriesPhone: profile.eventEnquiriesPhone, eventEnquiriesEmail: profile.eventEnquiriesEmail,
  });
});

const WORK_TEMPLATE = [
  ["Approve event brief and success measures", "Governance", "before_event", "GeneralManager", -90, "high", true],
  ["Lock budget and approval thresholds", "Finance", "before_event", "Finance", -75, "critical", true],
  ["Contract venue and complete accessibility review", "Venue", "before_event", "EventsTeam", -60, "high", true],
  ["Rehearse ticketing, scanning and mobile check-in", "Admissions", "before_event", "EventsTeam", -2, "critical", true],
  ["Open event command desk and incident log", "Live Operations", "event_day", "EventsTeam", 0, "critical", true],
  ["Reconcile gate count against issued tickets", "Admissions", "event_day", "CheckInStaff", 0, "high", true],
  ["Complete live payment and exception reconciliation", "Finance", "event_day", "Finance", 0, "critical", true],
  ["Close check-in and secure event evidence", "Records", "after_event", "EventsTeam", 1, "high", true],
  ["Reconcile revenue, refunds and non-paid allocations", "Finance", "after_event", "Finance", 3, "critical", true],
  ["Perform independent assurance review", "Internal Audit", "after_event", "InternalAuditor", 10, "high", true],
];
function workShape(w) {
  const owner = db.users.find((u) => u.userId === w.ownerUserId);
  return {
    ...w, ownerName: owner?.fullName || null,
    isOverdue: Boolean(w.dueAt && new Date(w.dueAt).getTime() < Date.now() && w.status !== "complete" && w.status !== "cancelled"),
  };
}
app.get("/api/EventOperations/events/:eventId", requireAuth([...STAFF]), (req, res) => {
  const event = db.events.find((e) => e.eventId === Number(req.params.eventId));
  if (!event) return fail(res, 404, "Event not found.");
  const items = db.workItems.filter((w) => w.eventId === event.eventId).map(workShape);
  res.json({
    eventInfo: { eventId: event.eventId, eventName: event.eventName, startDate: event.startDate, endDate: event.endDate, status: event.status, venue: event.venue },
    summary: {
      total: items.length, complete: items.filter((i) => i.status === "complete").length,
      inProgress: items.filter((i) => i.status === "in_progress").length, blocked: items.filter((i) => i.status === "blocked").length,
      overdue: items.filter((i) => i.isOverdue).length,
      criticalOpen: items.filter((i) => i.isCritical && i.status !== "complete" && i.status !== "cancelled").length,
    },
    items,
  });
});
app.post("/api/EventOperations/events/:eventId/initialize", requireAuth(["SystemAdmin", "EventsTeam"]), (req, res) => {
  const event = db.events.find((e) => e.eventId === Number(req.params.eventId));
  if (!event) return fail(res, 404, "Event not found.");
  const existing = new Set(db.workItems.filter((w) => w.eventId === event.eventId).map((w) => w.title.toLowerCase()));
  let added = 0;
  for (const [title, workstream, phase, ownerRole, offset, priority, critical] of WORK_TEMPLATE) {
    if (existing.has(title.toLowerCase())) continue;
    const due = new Date(phase === "after_event" ? event.endDate : event.startDate);
    due.setDate(due.getDate() + offset);
    db.workItems.push({
      eventWorkItemId: next("work"), eventId: event.eventId, title, description: title, phase, workstream,
      status: "not_started", priority, ownerRole, ownerUserId: null, dueAt: due.toISOString(), completedAt: null,
      isCritical: critical, evidenceReference: "", notes: "", createdByUserId: req.user.userId, updatedByUserId: req.user.userId,
      createdAt: now(), updatedAt: now(),
    });
    added += 1;
  }
  res.json({ added, message: added ? `${added} operating work items were created.` : "The operating template is already applied." });
});
app.post("/api/EventOperations/events/:eventId/work-items", requireAuth(["SystemAdmin", "EventsTeam"]), (req, res) => {
  const eventId = Number(req.params.eventId);
  if (!db.events.some((e) => e.eventId === eventId)) return fail(res, 404, "Event not found.");
  const item = {
    eventWorkItemId: next("work"), eventId, title: String(req.body.title || "").trim(), description: String(req.body.description || "").trim(),
    phase: req.body.phase, workstream: String(req.body.workstream || "").trim(), status: req.body.status || "not_started",
    priority: req.body.priority || "normal", ownerRole: req.body.ownerRole, ownerUserId: req.body.ownerUserId || null,
    dueAt: req.body.dueAt || null, completedAt: req.body.status === "complete" ? now() : null, isCritical: Boolean(req.body.isCritical),
    evidenceReference: String(req.body.evidenceReference || "").trim(), notes: String(req.body.notes || "").trim(),
    createdByUserId: req.user.userId, updatedByUserId: req.user.userId, createdAt: now(), updatedAt: now(),
  };
  db.workItems.push(item);
  res.json({ eventWorkItemId: item.eventWorkItemId });
});
app.put("/api/EventOperations/work-items/:id", requireAuth([...STAFF]), (req, res) => {
  const item = db.workItems.find((w) => w.eventWorkItemId === Number(req.params.id));
  if (!item) return fail(res, 404, "Work item not found.");
  if (!["SystemAdmin", "EventsTeam"].includes(req.user.role) && item.ownerRole !== req.user.role) return fail(res, 403, "Forbidden.");
  Object.assign(item, {
    title: String(req.body.title || item.title).trim(), description: String(req.body.description || "").trim(),
    phase: req.body.phase || item.phase, workstream: String(req.body.workstream || item.workstream).trim(),
    status: req.body.status || item.status, priority: req.body.priority || item.priority, ownerRole: req.body.ownerRole || item.ownerRole,
    ownerUserId: req.body.ownerUserId ?? item.ownerUserId, dueAt: req.body.dueAt ?? item.dueAt, isCritical: Boolean(req.body.isCritical),
    evidenceReference: String(req.body.evidenceReference || "").trim(), notes: String(req.body.notes || "").trim(),
    completedAt: req.body.status === "complete" ? (item.completedAt || now()) : null, updatedByUserId: req.user.userId, updatedAt: now(),
  });
  res.json({ eventWorkItemId: item.eventWorkItemId, status: item.status, completedAt: item.completedAt });
});

app.get("/api/finance-records/contributions", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const eventId = req.query.eventId ? Number(req.query.eventId) : null;
  res.json(db.contributions.filter((c) => !eventId || c.eventId === eventId).map((c) => ({ ...c, eventName: db.events.find((e) => e.eventId === c.eventId)?.eventName })));
});
app.post("/api/finance-records/contributions", requireAuth(["SystemAdmin", "Finance"]), (req, res) => {
  const item = {
    fundingContributionId: next("funding"), eventId: Number(req.body.eventId), organizationName: String(req.body.organizationName || "").trim(),
    contributorType: req.body.contributorType, contributionKind: req.body.contributionKind, description: String(req.body.description || "").trim(),
    agreedAmount: Number(req.body.agreedAmount || 0), receivedAmount: Number(req.body.receivedAmount || 0),
    currency: String(req.body.currency || "LSL").toUpperCase(), status: req.body.status || "pledged",
    receivedAt: req.body.receivedAt || null, createdByUserId: req.user.userId, createdAt: now(),
  };
  db.contributions.push(item);
  res.json({ fundingContributionId: item.fundingContributionId });
});
app.get("/api/finance-records/discounts", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (req, res) => {
  const eventId = req.query.eventId ? Number(req.query.eventId) : null;
  res.json(db.discounts.filter((d) => !eventId || d.eventId === eventId));
});
app.post("/api/finance-records/discounts", requireAuth(["SystemAdmin", "EventsTeam", "Finance"]), (req, res) => {
  const item = {
    discountCodeId: next("discount"), eventId: Number(req.body.eventId), code: String(req.body.code || "").trim().toUpperCase(),
    discountType: req.body.discountType, value: Number(req.body.value || 0), usageLimit: req.body.usageLimit ?? null,
    timesUsed: 0, startsAt: req.body.startsAt || null, expiresAt: req.body.expiresAt || null, isActive: req.body.isActive !== false,
    reason: String(req.body.reason || "").trim(), createdByUserId: req.user.userId, createdAt: now(),
  };
  db.discounts.push(item);
  res.json({ discountCodeId: item.discountCodeId, code: item.code });
});
app.get("/api/finance-records/credits", requireAuth(["SystemAdmin", "EventsTeam", "Finance", "InternalAuditor", "GeneralManager", "ManagingDirector"]), (_req, res) => res.json(db.credits));
app.post("/api/finance-records/credits", requireAuth(["SystemAdmin", "Finance"]), (req, res) => {
  const item = {
    creditTransactionId: next("credit"), attendeeId: Number(req.body.attendeeId), eventId: req.body.eventId || null,
    entryType: req.body.entryType, amount: Number(req.body.amount), currency: String(req.body.currency || "LSL").toUpperCase(),
    reason: String(req.body.reason || "").trim(), reference: `CR-${crypto.randomBytes(6).toString("hex")}`,
    authorizedByUserId: req.user.userId, createdAt: now(), expiresAt: req.body.expiresAt || null,
  };
  db.credits.push(item);
  res.json({ creditTransactionId: item.creditTransactionId, reference: item.reference, balance: item.amount });
});

app.get("/api/AttendeeTypes", (_req, res) => {
  res.json([
    { typeId: 1, typeName: "General", fee: 250 }, { typeId: 2, typeName: "Partner", fee: 0 },
    { typeId: 3, typeName: "Sponsor", fee: 0 }, { typeId: 4, typeName: "Speaker", fee: 0 },
    { typeId: 5, typeName: "VIP", fee: 550 }, { typeId: 6, typeName: "VVIP", fee: 1500 },
  ]);
});

app.post("/api/Registration/register", (_req, res) => res.status(410).json({ message: "Direct registration is closed. Create a client account, select an event, and request a ticket." }));
app.post("/api/Upgrade/upgrade", requireAuth(), (_req, res) => res.status(410).json({ message: "Ticket upgrades are paused until event-specific upgrade pricing and payment approval are configured." }));
app.get("/api/Upgrade/search", requireAuth(), (_req, res) => res.status(410).json({ message: "Ticket upgrades are paused until event-specific upgrade pricing and payment approval are configured." }));

function rewriteHtml(html) {
  const inject = `<script>try{localStorage.setItem("legacyApiBase", location.origin + "/api")}catch(e){}</script>`;
  html = html.replaceAll("https://unpkg.com/lucide@0.468.0/dist/umd/lucide.min.js", "/vendor/lucide-stub.js");
  html = html.replaceAll("https://unpkg.com/html5-qrcode@2.3.8/html5-qrcode.min.js", "/vendor/html5-qrcode-stub.js");
  html = html.replace(/<script src="assets\/app\.js[^"]*"><\/script>/, (match) => `${inject}\n  ${match}`);
  return html;
}

app.use("/vendor", express.static(VENDOR));
app.get("/scenery-guesthouse-logo.png", (_req, res) => res.sendFile(path.join(FRONTEND, "scenery-guesthouse-logo.png")));
app.get("/scenery-logo.png", (_req, res) => res.sendFile(path.join(FRONTEND, "scenery-logo.png")));
app.get("/scenery-logoo.png", (_req, res) => res.sendFile(path.join(FRONTEND, "scenery-logoo.png")));

app.use((req, res, next) => {
  if (req.path.startsWith("/api/")) return next();
  const target = path.join(FRONTEND, req.path === "/" ? "index.html" : req.path);
  if (!target.startsWith(FRONTEND)) return res.status(403).end();
  if (!fs.existsSync(target) || !fs.statSync(target).isFile()) return next();
  if (target.endsWith(".html")) {
    res.type("html").send(rewriteHtml(fs.readFileSync(target, "utf8")));
    return;
  }
  res.sendFile(target);
});

app.use((req, res) => {
  if (req.path.startsWith("/api/")) return fail(res, 404, "Not found.");
  res.status(404).type("text").send("Not found");
});

app.listen(PORT, "0.0.0.0", () => {
  console.log(`Scenery Events preview listening on 0.0.0.0:${PORT}`);
  console.log("Demo accounts:");
  console.log("  admin / AdminPass123!          (SystemAdmin)");
  console.log("  finance / FinancePass123!      (Finance)");
  console.log("  events / EventsPass123!        (EventsTeam)");
  console.log("  checkin / CheckinPass123!      (CheckInStaff)");
  console.log("  attendee@scenery.co.ls / Attendee123!  (Client)");
});
