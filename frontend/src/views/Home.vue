<script setup lang="ts">
import { ref, onMounted, onBeforeUnmount, nextTick } from "vue";
import gsap from "gsap";
import ScrollTrigger from "gsap/ScrollTrigger";
import anime from "animejs/lib/anime.es.js";

gsap.registerPlugin(ScrollTrigger);

// refs
const headerRef = ref<HTMLElement | null>(null);
const particlesRef = ref<HTMLDivElement | null>(null);

function mountParticles() {
  if (!particlesRef.value) return;
  const count = 40;
  const frag = document.createDocumentFragment();
  for (let i = 0; i < count; i++) {
    const s = document.createElement("span");
    s.className = "fx-bubble";
    s.style.left = Math.random() * 100 + "%";
    s.style.top = Math.random() * 100 + "%";
    const size = 6 + Math.random() * 14;
    s.style.width = size + "px";
    s.style.height = size + "px";
    frag.appendChild(s);
  }
  particlesRef.value.appendChild(frag);

  anime({
    targets: ".fx-bubble",
    translateY: () => anime.random(-25, 25),
    translateX: () => anime.random(-25, 25),
    opacity: [
      { value: 0.25, duration: 0 },
      { value: 0.7, duration: 800 },
    ],
    direction: "alternate",
    easing: "easeInOutSine",
    duration: 2600,
    delay: anime.stagger(55, { from: "center" }),
    loop: true,
  });
}

function headerIntro() {
  if (!headerRef.value) return;
  const tl = gsap.timeline();
  tl.from(".hero-title", {
    y: 30,
    opacity: 0,
    duration: 0.6,
    ease: "power3.out",
  })
    .from(".hero-sub", { y: 20, opacity: 0, duration: 0.5 }, "-=0.25")
    .from(
      ".hero-actions .btn",
      { y: 18, opacity: 0, stagger: 0.08, duration: 0.45 },
      "-=0.2"
    )
    .to(".hero-glow", { opacity: 1, duration: 1.2, ease: "power2.out" }, 0);

  gsap.to(".hero-bg", {
    yPercent: 10,
    ease: "none",
    scrollTrigger: {
      trigger: headerRef.value,
      start: "top top",
      end: "+=400",
      scrub: true,
    },
  });
}

/**
 * FIX "trống" khi chưa cuộn: dùng onEnter/onEnterBack để reveal NGAY nếu đã nằm trong viewport.
 * Thêm once:true để không cần cuộn lại và refresh sau mount để tính đúng vị trí.
 */
function sectionsReveal() {
  const els = gsap.utils.toArray<HTMLElement>(".reveal");
  els.forEach((el, i) => {
    const anim = gsap.fromTo(
      el,
      { y: 40, opacity: 0 },
      { y: 0, opacity: 1, duration: 0.8, ease: "power3.out" }
    );
    ScrollTrigger.create({
      trigger: el,
      start: "top 90%",
      onEnter: () => anim.play(),
      onEnterBack: () => anim.play(),
      once: true,
      invalidateOnRefresh: true,
    });
  });
}

// hover float nhẹ cho thẻ
function hoverFloatCards() {
  const cards = document.querySelectorAll<HTMLElement>(".feature-card");
  cards.forEach((el) => {
    const enter = () =>
      gsap.to(el, { y: -6, duration: 0.25, ease: "power2.out" });
    const leave = () =>
      gsap.to(el, { y: 0, duration: 0.25, ease: "power2.out" });
    el.addEventListener("mouseenter", enter);
    el.addEventListener("mouseleave", leave);
    (el as any)._enter = enter;
    (el as any)._leave = leave;
  });
}

function cleanupHoverFloatCards() {
  const cards = document.querySelectorAll<HTMLElement>(".feature-card");
  cards.forEach((el) => {
    const enter = (el as any)._enter as () => void;
    const leave = (el as any)._leave as () => void;
    if (enter) el.removeEventListener("mouseenter", enter);
    if (leave) el.removeEventListener("mouseleave", leave);
  });
}

onMounted(async () => {
  await nextTick();
  mountParticles();
  headerIntro();
  sectionsReveal();
  hoverFloatCards();

  // Bắt buộc refresh sau mount để ScrollTrigger nhận diện phần đang thấy
  setTimeout(() => ScrollTrigger.refresh(), 50);
});

onBeforeUnmount(() => {
  cleanupHoverFloatCards();
});
</script>

<template>
  <div class="landing-wrapper position-relative">
    <!-- Floating particles -->
    <div ref="particlesRef" class="fx-particles" />

    <!-- HERO: giới thiệu -->
    <section
      ref="headerRef"
      class="hero-section rounded-4 p-4 p-md-5 mb-5 position-relative overflow-hidden"
    >
      <div class="hero-bg position-absolute top-0 start-0 w-100 h-100" />
      <div class="hero-glow position-absolute" />
      <div class="position-relative">
        <h1 class="hero-title fw-bold display-5 mb-2 text-white">
          Hệ Chuyên Gia Sức Khỏe
        </h1>
        <p class="hero-sub text-white-50 mb-3">
          Trợ lý y tế thông minh giúp bác sĩ và cơ sở y tế làm việc nhanh hơn,
          chính xác hơn, thân thiện hơn với bệnh nhân.
        </p>
        <div class="hero-actions d-flex flex-wrap gap-2">
          <a class="btn btn-light btn-sm" href="#tinh-nang"
            ><i class="bi bi-stars"></i> Tính năng nổi bật</a
          >
          <a class="btn btn-outline-light btn-sm" href="#lien-he"
            ><i class="bi bi-envelope"></i> Liên hệ</a
          >
        </div>
      </div>
    </section>

    <!-- SECTION: TÍNH NẲNG CHÍNH -->
    <section id="tinh-nang" class="reveal mb-5">
      <div class="row g-3">
        <div class="col-lg-4 col-md-6">
          <div class="card feature-card glass p-4 border-0 h-100">
            <div class="d-flex align-items-center mb-2 gap-2">
              <i class="bi bi-robot fs-3 text-primary"></i>
              <h5 class="mb-0">Chẩn đoán hỗ trợ AI</h5>
            </div>
            <p class="text-muted mb-0">
              Mô-đun gợi ý chẩn đoán dựa trên triệu chứng, giải thích logic rõ
              ràng để bác sĩ tham khảo.
            </p>
          </div>
        </div>
        <div class="col-lg-4 col-md-6">
          <div class="card feature-card glass p-4 border-0 h-100">
            <div class="d-flex align-items-center mb-2 gap-2">
              <i class="bi bi-shield-check fs-3 text-success"></i>
              <h5 class="mb-0">Bảo mật & phân quyền</h5>
            </div>
            <p class="text-muted mb-0">
              Đăng nhập an toàn, vai trò Admin/Bác sĩ, kiểm soát truy cập theo
              chức năng.
            </p>
          </div>
        </div>
        <div class="col-lg-4 col-md-6">
          <div class="card feature-card glass p-4 border-0 h-100">
            <div class="d-flex align-items-center mb-2 gap-2">
              <i class="bi bi-speedometer2 fs-3 text-warning"></i>
              <h5 class="mb-0">Giao diện siêu mượt</h5>
            </div>
            <p class="text-muted mb-0">
              Hiệu ứng GSAP/Anime.js tinh tế, tối ưu trải nghiệm, tối giản thao
              tác.
            </p>
          </div>
        </div>
      </div>
    </section>

    <!-- SECTION: GIỚI THIỆU NGẮN -->
    <section class="reveal mb-5">
      <div class="card glass border-0 p-4 p-md-5">
        <div class="row align-items-center g-4">
          <div class="col-md-7">
            <h3 class="mb-2">
              Giải pháp phù hợp cho phòng khám & bệnh viện vừa và nhỏ
            </h3>
            <p class="text-muted mb-3">
              Tích hợp nhanh với quy trình hiện tại, triển khai đơn giản. Hệ
              thống ưu tiên tốc độ, độ tin cậy và an toàn dữ liệu.
            </p>
            <ul class="list-unstyled m-0">
              <li class="mb-2">
                <i class="bi bi-check2-circle text-success me-2"></i>Quản lý hồ
                sơ bệnh nhân trực quan
              </li>
              <li class="mb-2">
                <i class="bi bi-check2-circle text-success me-2"></i>Tư vấn y tế
                có giải thích
              </li>
              <li class="mb-2">
                <i class="bi bi-check2-circle text-success me-2"></i>Hỗ trợ quy
                trình khám – lưu hồ sơ – theo dõi
              </li>
            </ul>
          </div>
          <div class="col-md-5">
            <div
              class="preview-card rounded-4 overflow-hidden position-relative"
            >
              <div class="preview-skeleton" />
              <div class="preview-glow" />
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- SECTION: QUY TRÌNH 3 BƯỚC -->
    <section class="reveal mb-5">
      <div class="row g-3">
        <div class="col-md-4">
          <div class="card glass border-0 p-4 h-100">
            <div class="d-flex align-items-center mb-2 gap-2">
              <span class="step-index">1</span>
              <h5 class="mb-0">Đăng nhập</h5>
            </div>
            <p class="text-muted mb-0">
              Phân quyền rõ ràng, tài khoản Admin/Bác sĩ.
            </p>
          </div>
        </div>
        <div class="col-md-4">
          <div class="card glass border-0 p-4 h-100">
            <div class="d-flex align-items-center mb-2 gap-2">
              <span class="step-index">2</span>
              <h5 class="mb-0">Quản lý khám</h5>
            </div>
            <p class="text-muted mb-0">
              Tạo bệnh nhân, ghi nhận triệu chứng, tham khảo gợi ý có giải
              thích.
            </p>
          </div>
        </div>
        <div class="col-md-4">
          <div class="card glass border-0 p-4 h-100">
            <div class="d-flex align-items-center mb-2 gap-2">
              <span class="step-index">3</span>
              <h5 class="mb-0">Theo dõi</h5>
            </div>
            <p class="text-muted mb-0">
              Lưu hồ sơ, xem lại ca khám, xuất báo cáo khi cần.
            </p>
          </div>
        </div>
      </div>
    </section>

    <!-- SECTION: FAQ NGẮN -->
    <section class="reveal mb-5">
      <div class="card glass border-0 p-4">
        <h5 class="mb-3">Câu hỏi thường gặp</h5>
        <div class="accordion accordion-flush" id="faq">
          <div class="accordion-item">
            <h2 class="accordion-header" id="q1">
              <button
                class="accordion-button collapsed"
                type="button"
                data-bs-toggle="collapse"
                data-bs-target="#a1"
              >
                Hệ thống có lưu dữ liệu bệnh nhân không?
              </button>
            </h2>
            <div
              id="a1"
              class="accordion-collapse collapse"
              data-bs-parent="#faq"
            >
              <div class="accordion-body">
                Có. Dữ liệu được lưu theo chính sách bảo mật nội bộ, chỉ người
                có quyền mới truy cập.
              </div>
            </div>
          </div>
          <div class="accordion-item">
            <h2 class="accordion-header" id="q2">
              <button
                class="accordion-button collapsed"
                type="button"
                data-bs-toggle="collapse"
                data-bs-target="#a2"
              >
                Có thể dùng offline không?
              </button>
            </h2>
            <div
              id="a2"
              class="accordion-collapse collapse"
              data-bs-parent="#faq"
            >
              <div class="accordion-body">
                Mặc định chạy online. Có thể cấu hình bản cục bộ cho môi trường
                nội bộ.
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- SECTION: CTA -->
    <section id="lien-he" class="reveal mb-4">
      <div class="card glass border-0 p-4 p-md-5 text-center">
        <h4 class="mb-2">Sẵn sàng trải nghiệm?</h4>
        <p class="text-muted mb-3">
          Liên hệ để được demo và tư vấn triển khai phù hợp với quy mô của bạn.
        </p>
        <a class="btn btn-primary" href="#">Đặt lịch demo</a>
      </div>
    </section>
  </div>
</template>

<style scoped>
/* ========= HERO ========= */
.hero-section {
  background: radial-gradient(
      90% 120% at 0% 0%,
      #0d6efd 0%,
      rgba(13, 110, 253, 0.6) 40%,
      transparent 70%
    ),
    radial-gradient(
      60% 120% at 100% 0%,
      #20c997 0%,
      rgba(32, 201, 151, 0.5) 35%,
      transparent 65%
    ),
    linear-gradient(135deg, #051937 0%, #004d7a 50%, #008793 100%);
  box-shadow: inset 0 0 80px rgba(255, 255, 255, 0.06);
}
.hero-glow {
  inset: -20% -20% auto auto;
  width: 40vmax;
  height: 40vmax;
  background: radial-gradient(
    circle,
    rgba(255, 255, 255, 0.15),
    transparent 60%
  );
  filter: blur(40px);
  opacity: 0;
  pointer-events: none;
}
.hero-title {
  text-shadow: 0 6px 24px rgba(0, 0, 0, 0.35);
}

/* ========= PARTICLES ========= */
.fx-particles {
  position: absolute;
  inset: 0;
  pointer-events: none;
  overflow: hidden;
  z-index: 0;
}
.fx-bubble {
  position: absolute;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.15);
  box-shadow: 0 0 20px rgba(255, 255, 255, 0.15);
}

/* ========= GLASS ========= */
.glass {
  background: rgba(255, 255, 255, 0.06) !important;
  backdrop-filter: saturate(120%) blur(10px);
  -webkit-backdrop-filter: saturate(120%) blur(10px);
  border: 1px solid rgba(255, 255, 255, 0.12) !important;
}

/* ========= PREVIEW CARD ========= */
.preview-card {
  background: linear-gradient(
    135deg,
    rgba(13, 110, 253, 0.2),
    rgba(32, 201, 151, 0.2)
  );
  height: 220px;
}
.preview-skeleton {
  position: absolute;
  inset: 0;
  background: repeating-linear-gradient(
    90deg,
    rgba(255, 255, 255, 0.08) 0,
    rgba(255, 255, 255, 0.08) 8px,
    transparent 8px,
    transparent 16px
  );
}
.preview-glow {
  position: absolute;
  inset: auto -20% -20% auto;
  width: 30vmax;
  height: 30vmax;
  background: radial-gradient(
    circle,
    rgba(255, 255, 255, 0.2),
    transparent 60%
  );
  filter: blur(30px);
}

/* ========= FEATURE CARDS ========= */
.feature-card {
  border-radius: 16px;
  transition: transform 0.2s ease, box-shadow 0.2s ease;
}
.feature-card:hover {
  box-shadow: 0 10px 26px rgba(0, 0, 0, 0.18) !important;
}

/* ========= STEPS ========= */
.step-index {
  width: 28px;
  height: 28px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: 999px;
  background: rgba(13, 110, 253, 0.12);
  color: #0d6efd;
  font-weight: 600;
}

/* ========= WRAPPER ========= */
.landing-wrapper {
  isolation: isolate;
}
</style>
