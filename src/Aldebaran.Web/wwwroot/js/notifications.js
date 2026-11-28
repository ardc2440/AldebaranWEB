window.aldebaranNotifications = {

    async requestPermission() {

        if (!("Notification" in window)) return false;

        if (Notification.permission === "granted") return true;

        const permission = await Notification.requestPermission();

        return permission === "granted";
    },

    show(title, message, url) {

        if (!("Notification" in window)) return;

        if (Notification.permission !== "granted") return;

        const notification = new Notification(title, { body: message, icon: '/favicon.ico' });

        if (url) {
            notification.onclick = () => {
                window.focus();
                window.location.href = url;
                notification.close();
            };
        }
    }
};